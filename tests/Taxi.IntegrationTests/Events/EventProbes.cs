using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Taxi.IntegrationTests.Support;
using Taxi.Persistence;
using Taxi.Persistence.Events;
using Taxi.Shared.Events;
using Taxi.Shared.Primitives;

namespace Taxi.IntegrationTests.Events;

/// <summary>The event of the tests. The module <c>Sender</c> publishes it and <c>Receiver</c> handles it.</summary>
internal sealed record RecordChanged(string Key, long Number) : IDomainEvent
{
    public static string EventName => "sender.record.changed.v1";
}

internal sealed class SenderRecord : IRowVersioned
{
    public Guid Id { get; init; }

    public required string Name { get; set; }

    public long RowVersion { get; private set; }
}

/// <summary>What a handler wrote. Nothing in the table prevents a second row for the same event.</summary>
internal sealed class ReceivedRow
{
    public Guid Id { get; init; }

    public Guid EventId { get; init; }

    public long Number { get; init; }
}

internal sealed class SenderDbContext(DbContextOptions<SenderDbContext> options) : ModuleDbContext(options, Module)
{
    public const string Module = "Sender";

    public DbSet<SenderRecord> SenderRecords => Set<SenderRecord>();

    protected override void ConfigureModel(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SenderRecord>().HasIndex(record => record.Name).IsUnique();
        modelBuilder.MapEvents();
    }
}

internal sealed class ReceiverDbContext(DbContextOptions<ReceiverDbContext> options) : ModuleDbContext(options, Module)
{
    public const string Module = "Receiver";

    public DbSet<ReceivedRow> ReceivedRows => Set<ReceivedRow>();

    protected override void ConfigureModel(ModelBuilder modelBuilder) => modelBuilder.MapEvents();
}

/// <summary>One call of a handler.</summary>
internal sealed record Call(string Host, EventEnvelope<RecordChanged> Envelope, long Start, long End, string? Trace);

/// <summary>What the handlers of all hosts of a test did, and what they are told to do.</summary>
internal sealed class Recorder
{
    private readonly ConcurrentQueue<Call> _calls = new();

    /// <summary>Runs inside the handler. An exception of it is one of the handler.</summary>
    public Func<EventEnvelope<RecordChanged>, CancellationToken, Task> Behaviour { get; set; } = (_, _) => Task.CompletedTask;

    public IReadOnlyList<Call> Calls => [.. _calls];

    /// <summary>How often <see cref="CountingHandler"/> was called.</summary>
    public int Counted;

    /// <summary>Set when <see cref="CrashingHandler"/> has ended the connection of its dispatcher.</summary>
    public volatile bool Crashed;

    public async Task RunAsync(string host, EventEnvelope<RecordChanged> envelope, CancellationToken cancellationToken)
    {
        var start = Stopwatch.GetTimestamp();
        try
        {
            await Behaviour(envelope, cancellationToken);
        }
        finally
        {
            _calls.Enqueue(new(host, envelope, start, Stopwatch.GetTimestamp(), Activity.Current?.TraceId.ToHexString()));
        }
    }
}

internal sealed record HostName(string Value);

/// <summary>A handler that writes nothing.</summary>
internal sealed class PlainHandler(Recorder recorder, HostName host) : IHandles<RecordChanged>
{
    public Task HandleAsync(EventEnvelope<RecordChanged> envelope, CancellationToken cancellationToken) =>
        recorder.RunAsync(host.Value, envelope, cancellationToken);
}

/// <summary>A handler that writes to the database of its module, and only then does what the test says.</summary>
internal sealed class WritingHandler(ReceiverDbContext context, Recorder recorder, HostName host) : IHandles<RecordChanged>
{
    public async Task HandleAsync(EventEnvelope<RecordChanged> envelope, CancellationToken cancellationToken)
    {
        context.Set<ReceivedRow>().Add(new() { Id = Guid.CreateVersion7(), EventId = envelope.EventId, Number = envelope.Data.Number });
        await context.SaveChangesAsync(cancellationToken);
        await recorder.RunAsync(host.Value, envelope, cancellationToken);
    }
}

/// <summary>A second handler of the same event. It always succeeds.</summary>
internal sealed class CountingHandler(Recorder recorder) : IHandles<RecordChanged>
{
    public Task HandleAsync(EventEnvelope<RecordChanged> envelope, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref recorder.Counted);
        return Task.CompletedTask;
    }
}

/// <summary>
/// Ends the connection on which the dispatcher holds the event. For the database this is what a
/// crash of the server is: the transaction is open and its other side is gone. Another worker can look for an event at
/// this moment. Its transaction holds nothing, so it has no number, and it is not the one that crashes.
/// </summary>
internal sealed class CrashingHandler(NpgsqlDataSource source, Recorder recorder) : IHandles<RecordChanged>
{
    public async Task HandleAsync(EventEnvelope<RecordChanged> envelope, CancellationToken cancellationToken)
    {
        await using var command = source.CreateCommand(
            """
            SELECT count(pg_terminate_backend(pid)) FROM pg_stat_activity
            WHERE datname = current_database() AND state = 'idle in transaction' AND backend_xid IS NOT NULL
            """);
        Assert.Equal(1L, await command.ExecuteScalarAsync(cancellationToken));
        recorder.Crashed = true;
    }
}

/// <summary>Starts hosts of the server with the two modules of the tests.</summary>
internal static class EventHost
{
    /// <summary>A server that stores events and delivers none.</summary>
    public static readonly Action<EventOptions> NoDelivery = options => options.Workers = 0;

    public static async Task<TaxiHost> StartAsync(
        string connection,
        string name,
        Recorder recorder,
        Action<IServiceCollection>? handlers = null,
        Action<EventOptions>? options = null,
        Action<IWebHostBuilder>? configure = null)
    {
        var host = new TaxiHost(connection, builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddModuleDbContext<SenderDbContext>(SenderDbContext.Module);
                services.AddModuleDbContext<ReceiverDbContext>(ReceiverDbContext.Module);
                services.AddSingleton(recorder).AddSingleton(new HostName(name));
                services.Configure<EventOptions>(events => events.Workers = new EventOptions().Workers);
                handlers?.Invoke(services);
                if (options is not null)
                {
                    services.Configure(options);
                }
            });
            configure?.Invoke(builder);
        });
        // The access starts the host. Then one answer shows that it runs.
        using var client = host.CreateClient();
        await client.AskAsync("/health");
        return host;
    }

    public static async Task CreateTablesAsync(TestDatabase database)
    {
        await database.ExecuteAsync("DROP SCHEMA IF EXISTS sender CASCADE; DROP SCHEMA IF EXISTS receiver CASCADE");
        await using var host = await StartAsync(database.Connection, "tables", new(), options: options =>
        {
            NoDelivery(options);
            options.DatabasePause = TimeSpan.FromHours(1);
        });
        await using var scope = host.Services.CreateAsyncScope();
        foreach (var context in (DbContext[])
            [scope.ServiceProvider.GetRequiredService<SenderDbContext>(), scope.ServiceProvider.GetRequiredService<ReceiverDbContext>()])
        {
            await context.GetService<IRelationalDatabaseCreator>().CreateTablesAsync(TestContext.Current.CancellationToken);
        }
    }

    /// <summary>Stores events of one key with the sequences 1 to <paramref name="count"/>, in one save.</summary>
    public static async Task PublishAsync(this TaxiHost host, string key, int count = 1)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var publisher = scope.ServiceProvider.GetRequiredService<IEventPublisher>();
        // The last one first, so that the order of storing is not the order that is expected.
        for (var number = count; number > 0; number--)
        {
            publisher.Publish(new RecordChanged(key, number), key, number);
        }

        await scope.ServiceProvider.GetRequiredService<SenderDbContext>().SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Waits for something that the dispatcher does. It fails after ten seconds.</summary>
    public static async Task WaitUntilAsync(Func<Task<bool>> condition)
    {
        var start = Stopwatch.GetTimestamp();
        while (!await condition())
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < TimeSpan.FromSeconds(10), "It did not happen within ten seconds.");
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }
    }

    public static Task WaitUntilAsync(Func<bool> condition) => WaitUntilAsync(() => Task.FromResult(condition()));
}
