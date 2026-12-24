using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Admin.Infrastructure;
using Taxi.Persistence.Events;
using Taxi.Shared.Audit;
using Taxi.Shared.Errors;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Audit;

/// <summary>The way into the audit log, the refusal of the database, and the reading (C-14).</summary>
public sealed class AuditLogTests(TestDatabase database) : IClassFixture<TestDatabase>, IAsyncLifetime
{
    private static readonly StaffCaller Auditor = Staff("auditor", Permissions.Support.AuditView);

    private readonly TestClock _clock = new();
    private TaxiHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await database.MigrateOnceAsync();
        _host = Start();
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    // The way in

    [Fact]
    public async Task An_entry_has_the_time_of_its_change_and_is_written_once()
    {
        var subject = NewKey();
        await using var silent = Start(EventHost.NoDelivery);
        var actor = Staff("sara");
        var changedAt = _clock.GetUtcNow();

        await ChangeAsync(silent, Actor.Of(actor), subject, AuditChange.Of("value", "4", "6"), AuditChange.OfPhone("phone", null, "+963944123456"));

        _clock.Advance(TimeSpan.FromHours(3));
        var entry = Assert.Single(await ReadAsync(new() { SubjectKind = "setting", SubjectId = subject }, 1));
        Assert.Equal(changedAt, entry.OccurredAt);
        Assert.Equal((actor.AccountId, "sara", "admin.setting.changed"), (entry.ActorId!.Value, entry.ActorName, entry.Action));
        Assert.Equal(
            ["value Plain 4 6", "phone Phone  +963944123456"],
            entry.Changes.Select(change => $"{change.Field} {change.Kind} {string.Join(',', change.Before)} {string.Join(',', change.After)}"));

        // The same record a second time, as after a server that ended before it could note the first one.
        await database.ExecuteAsync(
            $"UPDATE admin.outbox_events SET handled_at = NULL, completed_handlers = array[]::text[] WHERE body ->> 'subjectId' = '{subject}'");
        await WaitUntilDeliveredAsync();
        Assert.Single(await ReadAsync(new() { SubjectKind = "setting", SubjectId = subject }, 1));
    }

    [Fact]
    public async Task The_system_is_an_actor_without_an_account()
    {
        var subject = NewKey();

        await ChangeAsync(_host, Actor.System, subject);

        var entry = Assert.Single(await ReadAsync(new() { SubjectKind = "setting", SubjectId = subject }, 1));
        Assert.Equal((null, null, null), (entry.ActorId, entry.ActorName, entry.NetworkAddress));
    }

    [Fact]
    public async Task A_change_whose_record_is_too_large_is_not_saved()
    {
        var subject = NewKey();

        await Assert.ThrowsAnyAsync<ArgumentException>(
            () => ChangeAsync(_host, Actor.System, subject, AuditChange.Of("value", null, new string('a', 64 * 1024))));

        Assert.Equal([0L], await SavedAsync(subject));
    }

    [Fact]
    public async Task A_change_whose_record_cannot_be_stored_is_not_saved()
    {
        var subject = NewKey();
        await database.ExecuteAsync(
            $"""
            ALTER TABLE admin.outbox_events ADD CONSTRAINT refused CHECK (body ->> 'subjectId' IS DISTINCT FROM '{subject}')
            """);

        await Assert.ThrowsAsync<DbUpdateException>(() => ChangeAsync(_host, Actor.System, subject));

        Assert.Equal([0L], await SavedAsync(subject));
        await database.ExecuteAsync("ALTER TABLE admin.outbox_events DROP CONSTRAINT refused");
        await ChangeAsync(_host, Actor.System, subject);
        Assert.Equal([1L], await SavedAsync(subject));
    }

    // The refusal

    [Fact]
    public async Task The_database_refuses_an_update_a_deletion_and_an_emptying_also_from_the_application()
    {
        var subject = NewKey();
        await ChangeAsync(_host, Actor.System, subject);
        await ReadAsync(new() { SubjectKind = "setting", SubjectId = subject }, 1);
        Assert.Equal([PostgresServer.ApplicationRole], await database.QueryAsync<string>("SELECT current_user::text"));

        await AssertRefusedAsync();
        // The application owns the table, so it could take the right back. The trigger still refuses.
        await database.ExecuteAsync("GRANT UPDATE, DELETE, TRUNCATE ON support.audit_entries TO CURRENT_USER");
        await AssertRefusedAsync();

        Assert.Single(await ReadAsync(new() { SubjectKind = "setting", SubjectId = subject }, 1));

        async Task AssertRefusedAsync()
        {
            foreach (var sql in (string[])
                ["UPDATE support.audit_entries SET action = 'x'", "DELETE FROM support.audit_entries", "TRUNCATE support.audit_entries"])
            {
                var refusal = await Assert.ThrowsAsync<PostgresException>(() => database.ExecuteAsync(sql));
                Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, refusal.SqlState);
            }
        }
    }

    // The reading

    [Fact]
    public async Task The_log_is_read_by_actor_and_day_and_the_newest_entry_is_first()
    {
        StaffCaller[] staff = [.. Enumerable.Range(1, 5).Select(number => Staff($"member{number}"))];
        var firstDay = _clock.GetUtcNow();
        for (var number = 0; number < 100; number++)
        {
            await ChangeAsync(_host, Actor.Of(staff[number % 5]), NewKey());
            _clock.Advance(TimeSpan.FromHours(1));
        }

        await WaitUntilDeliveredAsync();
        var filter = new AuditFilter { ActorId = staff[2].AccountId, From = firstDay.AddDays(1), Until = firstDay.AddDays(2) };

        // Every fifth hour from the third one: 27, 32, 37, 42 and 47.
        var found = await ReadAsync(filter, 5);
        Assert.Equal(
            ((int[])[47, 42, 37, 32, 27]).Select(hour => firstDay.AddHours(hour)), found.Select(entry => entry.OccurredAt));
        Assert.All(found, entry => Assert.Equal("member3", entry.ActorName));

        var second = await PageAsync(filter with { PageSize = 2, Page = 2 });
        Assert.Equal(5, second.Total);
        Assert.Equal(found.Skip(2).Take(2).Select(entry => entry.Id), second.Entries.Select(entry => entry.Id));
    }

    [Fact]
    public async Task The_log_is_read_by_action_and_by_record()
    {
        var subject = NewKey();
        await ChangeAsync(_host, Actor.System, subject);
        await ReadAsync(new() { SubjectKind = "setting", SubjectId = subject }, 1);

        Assert.Equal(0, (await PageAsync(new() { SubjectKind = "setting", SubjectId = subject, Action = "admin.setting.deleted" })).Total);
        Assert.Equal(1, (await PageAsync(new() { SubjectKind = "setting", SubjectId = subject, Action = "admin.setting.changed" })).Total);
        Assert.Equal(0, (await PageAsync(new() { SubjectKind = "role", SubjectId = subject })).Total);
    }

    [Fact]
    public async Task A_reader_without_the_permission_gets_nothing()
    {
        var refusal = await Assert.ThrowsAsync<AppException>(
            () => PageAsync(new(), Staff("helper", [.. Permissions.All.Except([Permissions.Support.AuditView])])));

        Assert.Equal(CommonErrors.PermissionDenied, refusal.Error);
    }

    [Fact]
    public async Task A_filter_outside_its_limits_is_refused()
    {
        var refusal = await Assert.ThrowsAsync<AppException>(() => PageAsync(new() { SubjectId = "1", Page = 0, PageSize = 101 }));

        Assert.Equal(["page", "pageSize", "subjectKind"], refusal.Fields!.Keys.Order(StringComparer.Ordinal));
    }

    private static StaffCaller Staff(string userName, params string[] permissions) => new()
    {
        AccountId = Guid.NewGuid(),
        SessionId = Guid.NewGuid(),
        UserName = userName,
        Name = userName,
        Language = Language.Arabic,
        Roles = [],
        Permissions = permissions.ToHashSet(),
    };

    private static string NewKey() => $"cfg.test.k{Guid.NewGuid():N}";

    private TaxiHost Start(Action<EventOptions>? options = null) => new(database.Connection, builder =>
        builder.ConfigureServices(services =>
        {
            services.AddSingleton<TimeProvider>(_clock);
            services.Configure(options ?? (events => events.PollInterval = TimeSpan.FromMilliseconds(20)));
        }));

    /// <summary>A change of the module Admin with its record, as a service of the module makes it.</summary>
    private async Task ChangeAsync(TaxiHost host, Actor actor, string key, params AuditChange[] changes)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AdminDbContext>();
        context.Settings.Add(new() { Id = Guid.CreateVersion7(), Key = key, Scope = "global", Value = "6", UpdatedAt = _clock.GetUtcNow() });
        scope.ServiceProvider.GetRequiredService<IAuditLog>().Record(actor, new("admin.setting.changed", "setting", key, changes));
        await context.SaveChangesAsync(Cancellation);
    }

    private Task<List<long>> SavedAsync(string key) =>
        database.QueryAsync<long>($"SELECT count(*) FROM admin.settings WHERE key = '{key}'");

    private Task WaitUntilDeliveredAsync() => EventHost.WaitUntilAsync(async () =>
        await database.QueryAsync<long>("SELECT count(*) FROM admin.outbox_events WHERE handled_at IS NULL") is [0L]);

    /// <summary>The entries of a filter, as soon as there are as many as the test expects.</summary>
    private async Task<IReadOnlyList<AuditEntryView>> ReadAsync(AuditFilter filter, int count)
    {
        await EventHost.WaitUntilAsync(async () => (await PageAsync(filter)).Total >= count);
        return (await PageAsync(filter)).Entries;
    }

    private async Task<AuditPage> PageAsync(AuditFilter filter, StaffCaller? reader = null)
    {
        await using var scope = _host.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IAuditReader>().ReadAsync(reader ?? Auditor, filter, Cancellation);
    }
}
