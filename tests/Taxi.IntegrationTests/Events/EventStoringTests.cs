using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Taxi.IntegrationTests.Support;
using Taxi.Persistence;
using Taxi.Shared.Events;

namespace Taxi.IntegrationTests.Events;

/// <summary>A change and its event are stored together or not at all, and what a handler receives of them.</summary>
public sealed class EventStoringTests(TestDatabase database) : EventTestBase(database)
{
    // The change and its event

    [Fact]
    public async Task A_change_and_its_event_are_stored_together()
    {
        await using var host = await StartAsync("one", options: EventHost.NoDelivery);

        await ChangeAsync(host, "first", _ => Task.CompletedTask);

        Assert.Equal(["first"], await Database.QueryAsync<string>("SELECT name FROM sender.sender_records"));
        Assert.Equal(
            ["sender.record.changed.v1 first 1"],
            await Database.QueryAsync<string>("SELECT concat_ws(' ', type, ordering_key, sequence) FROM sender.outbox_events"));
        Assert.Equal([1L], await Database.QueryAsync<long>("SELECT row_version FROM sender.sender_records"));
    }

    [Fact]
    public async Task A_transaction_that_fails_after_the_event_was_written_leaves_neither()
    {
        await using var host = await StartAsync("one", options: EventHost.NoDelivery);
        List<int> written = [];

        var failure = await Assert.ThrowsAsync<PostgresException>(() => ChangeAsync(host, "first", async context =>
        {
            written = await context.Database
                .SqlQueryRaw<int>("SELECT count(*)::int AS \"Value\" FROM sender.outbox_events").ToListAsync(Cancellation);
            await context.Database.ExecuteSqlRawAsync("SELECT 1/0", Cancellation);
        }));

        Assert.Equal(PostgresErrorCodes.DivisionByZero, failure.SqlState);
        Assert.Equal([1], written);
        Assert.Equal([0L], await CountAsync("sender.sender_records"));
        Assert.Equal([0L], await CountAsync("sender.outbox_events"));
    }

    [Fact]
    public async Task A_change_that_the_database_refuses_leaves_no_event()
    {
        await using var host = await StartAsync("one", options: EventHost.NoDelivery);
        await ChangeAsync(host, "same", _ => Task.CompletedTask);

        await Assert.ThrowsAsync<DbUpdateException>(() => ChangeAsync(host, "same", _ => Task.CompletedTask));

        Assert.Equal([1L], await CountAsync("sender.outbox_events"));
    }

    // The rest

    [Fact]
    public async Task The_envelope_has_every_part_and_the_handler_continues_the_trace()
    {
        await using var host = await StartAsync("one", Plain);
        using var request = new Activity("request").Start();
        var before = DateTimeOffset.UtcNow.AddSeconds(-1);

        await host.PublishAsync("a");

        await WaitForHandledAsync(1);
        var (_, envelope, _, _, trace) = Assert.Single(Recorder.Calls);
        Assert.Equal(7, envelope.EventId.Version);
        Assert.Equal(("sender.record.changed.v1", 1, "a", 1L), (envelope.Type, envelope.Version, envelope.OrderingKey, envelope.Sequence));
        Assert.InRange(envelope.OccurredAt, before, DateTimeOffset.UtcNow.AddSeconds(1));
        Assert.Equal(TimeSpan.Zero, envelope.OccurredAt.Offset);
        Assert.Equal(new RecordChanged("a", 1), envelope.Data);
        Assert.Equal(request.TraceId.ToHexString(), trace);
        Assert.Equal(
            ["""{"key": "a", "number": 1}"""],
            await Database.QueryAsync<string>("SELECT body::text FROM sender.outbox_events"));
    }

    [Fact]
    public async Task An_event_without_a_handler_is_done()
    {
        await using var host = await StartAsync("one");

        await host.PublishAsync("a");

        await WaitForHandledAsync(1);
    }

    [Fact]
    public async Task Old_rows_are_removed_and_a_parked_event_stays()
    {
        await using (var sender = await StartAsync("sender", options: EventHost.NoDelivery))
        {
            await sender.PublishAsync("a", 3);
        }

        await Database.ExecuteAsync(
            """
            UPDATE sender.outbox_events SET handled_at = now() - interval '8 days' WHERE sequence = 1;
            UPDATE sender.outbox_events SET handled_at = now() - interval '6 days' WHERE sequence = 2;
            UPDATE sender.outbox_events SET parked_at = now() - interval '90 days' WHERE sequence = 3;
            INSERT INTO receiver.inbox_events (event_id, handler, handled_at) VALUES
                (gen_random_uuid(), 'old', now() - interval '31 days'), (gen_random_uuid(), 'new', now() - interval '29 days');
            """);
        await using var host = await StartAsync("one");

        await EventHost.WaitUntilAsync(async () => await CountAsync("sender.outbox_events") is [2L]
            && await CountAsync("receiver.inbox_events") is [1L]);
        Assert.Equal([2L, 3L], await StateAsync<long>("sequence"));
        Assert.Equal(["new"], await Database.QueryAsync<string>("SELECT handler FROM receiver.inbox_events"));
    }

    [Fact]
    public async Task A_module_that_does_not_ask_for_events_has_no_tables_for_them()
    {
        await using var host = new TaxiHost(TaxiHost.NoDatabase, builder => builder.ConfigureServices(
            services => services.AddModuleDbContext<ProbeDbContext>(ProbeDbContext.Module)));
        await using var scope = host.Services.CreateAsyncScope();

        var tables = scope.ServiceProvider.GetRequiredService<ProbeDbContext>().Model.GetEntityTypes().Select(type => type.GetTableName());

        Assert.Equal(["probe_areas", "probe_records"], tables.Distinct().Order());
    }

    /// <summary>Adds a record and its event in one transaction, then runs a step before the commit.</summary>
    private static async Task ChangeAsync(TaxiHost host, string name, Func<SenderDbContext, Task> beforeCommit)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<SenderDbContext>();
        var publisher = scope.ServiceProvider.GetRequiredService<IEventPublisher>();
        await using var transaction = await context.Database.BeginTransactionAsync(Cancellation);
        var record = new SenderRecord { Id = Guid.CreateVersion7(), Name = name };
        context.Add(record);
        publisher.PublishChange(new RecordChanged(name, 1), name, record);
        await context.SaveChangesAsync(Cancellation);
        await beforeCommit(context);
        await transaction.CommitAsync(Cancellation);
    }
}
