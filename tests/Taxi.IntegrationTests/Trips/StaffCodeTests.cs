using System.Text.Json;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Staff;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Audit;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>AC-20-g and AC-20-h: staff read a trip code and issue a new one through <see cref="IStaffTrips"/> (PLAN-20 section 3.5).</summary>
public sealed class StaffCodeTests(IdentityServer server) : IClassFixture<IdentityServer>, IAsyncLifetime
{
    private const string WrongState = "trips.invalid_transition";
    private const string NotAllowed = "common.permission_denied";

    /// <summary>The permission alone is enough, whatever else somebody may do.</summary>
    private static readonly Actor Sara = CatalogCalls.StaffWith(Permissions.Trips.TripCodeView);

    private TripHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await StartAsync(server);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    /// <summary>C-05/AC-7 and C-14/AC-5.</summary>
    [Theory]
    [InlineData("SystemAdmin", true)]
    [InlineData("OperationsSupervisor", true)]
    [InlineData("Accountant", false)]
    [InlineData("CustomerService", true)]
    [InlineData("Auditor", false)]
    public async Task Each_role_may_do_what_the_file_of_the_roles_says(string role, bool may)
    {
        var staff = CatalogCalls.StaffWith([.. RoleTable.Of(role)]);
        // The same answer for a trip that nobody knows: the permission comes first.
        Assert.All(await RefusalsAsync(staff, Guid.NewGuid()), refusal => Assert.Equal(may ? "common.not_found" : NotAllowed, refusal));

        var (id, _) = await ArrivedAsync();
        Assert.All(await RefusalsAsync(staff, id), refusal => Assert.Equal(may ? "" : NotAllowed, refusal));

        Assert.Equal(
            may ? [$"trips.trip_code.opened trip {staff.AccountId} readable=>true", $"trips.trip_code.renewed trip {staff.AccountId} was_locked=>false"] : [],
            await EntriesAsync(id));
    }

    [Theory]
    [InlineData(TripState.Searching)]
    [InlineData(TripState.InProgress)]
    [InlineData(TripState.AwaitingPayment)]
    [InlineData(TripState.Completed)]
    [InlineData(TripState.NoDriverFound)]
    [InlineData(TripState.Cancelled)]
    public async Task A_trip_whose_driver_waits_for_nobody_has_no_code(TripState state)
    {
        var id = await _host.SearchAsync(await _host.RiderAsync());
        await _host.MoveAsync(id, state, Guid.NewGuid());

        Assert.All(await RefusalsAsync(Sara, id), refusal => Assert.Equal(WrongState, refusal));
        Assert.Empty(await EntriesAsync(id));
    }

    [Fact]
    public async Task Staff_read_the_code_that_the_rider_reads()
    {
        var person = await _host.RiderAsync();
        var id = await _host.SearchAsync(person);
        await _host.MoveAsync(id, TripState.Accepted, Guid.NewGuid());
        var sequence = (await TripRows.ReadAsync(_host.Host, id)).RowVersion;

        var code = await OpenAsync(id);

        Assert.Equal((await person.AskAsync($"{Address}/{id}")).Member("code"), code.Code);
        // As the database keeps it.
        Assert.Equal((5, TripCodeSms.Waiting), (code.AttemptsLeft, code.Sms));
        // The database keeps microseconds.
        Assert.True((_host.Clock.GetUtcNow().AddSeconds(-1) - code.MadeAt!.Value).Duration() < TimeSpan.FromMilliseconds(1));
        // Nothing of the trip changed. Each reading has an entry.
        await OpenAsync(id);
        Assert.Equal(sequence, (await TripRows.ReadAsync(_host.Host, id)).RowVersion);
        Assert.Equal(2, (await EntriesAsync(id)).Count);
    }

    /// <summary>C-05/AC-9.</summary>
    [Fact]
    public async Task A_new_code_of_staff_opens_a_locked_trip_and_the_old_one_does_not()
    {
        var person = await _host.RiderAsync();
        var (id, driver) = await ArrivedAsync(person);
        var old = await LockAsync(id, driver);
        Assert.Equal((old, 0), (await OpenAsync(id) is var locked ? locked.Code : null, locked.AttemptsLeft));
        var sequence = (await TripRows.ReadAsync(_host.Host, id)).RowVersion;
        _host.Clock.Advance(TimeSpan.FromMinutes(1));

        var renewed = await RenewAsync(id);

        Assert.NotEqual(old, renewed.Code);
        Assert.Equal((5, TripCodeSms.Waiting), (renewed.AttemptsLeft, renewed.Sms));
        var seen = await person.AskAsync($"{Address}/{id}");
        Assert.Equal(renewed.Code, seen.Member("code"));
        // Both apps hear that they should read the trip, with the version that they find there.
        var trip = await TripRows.ReadAsync(_host.Host, id);
        Assert.Equal((sequence + 1, null), (trip.RowVersion, trip.CodeLockedAt));
        Assert.Equal(trip.RowVersion.ToString(System.Globalization.CultureInfo.InvariantCulture), seen.Member("sequence"));
        Assert.Equal(
            [$"driver {trip.RowVersion} {{}}", $"rider {trip.RowVersion} {{}}"],
            await _host.QueryAsync<string>(
                $"""
                SELECT concat_ws(' ', CASE WHEN body ->> 'group' LIKE '%{trip.DriverId}%' THEN 'driver' WHEN body ->> 'group' LIKE '%{trip.RiderId}%' THEN 'rider' END,
                    body ->> 'sequence', body ->> 'data')
                FROM trips.outbox_events WHERE body ->> 'type' = 'TripCodeRenewed' AND body::text LIKE '%{id}%' ORDER BY 1
                """));

        // The old one is a wrong one now, and the new one has all its attempts.
        var wrong = await StepAsync(driver, id, "start", new { code = old });
        Assert.Equal(("422 trips.code_wrong", "4"), (AppUser.Short(wrong), wrong.Member("attemptsLeft")));
        Assert.Equal("200", AppUser.Short(await StepAsync(driver, id, "start", new { code = renewed.Code })));
        Assert.Equal(
            [$"trips.trip_code.opened trip {Sara.AccountId} readable=>true", $"trips.trip_code.renewed trip {Sara.AccountId} was_locked=>true"], await EntriesAsync(id));
        Assert.Equal(
            [$"{null} ended", $"{Sara.AccountId} ended"],
            await _host.QueryAsync<string>(
                $"SELECT concat(issued_by, ' ', CASE WHEN ended_at IS NULL THEN 'counts' ELSE 'ended' END) FROM trips.trip_codes WHERE trip_id = '{id}' ORDER BY number"));
    }

    [Fact]
    public async Task A_new_code_can_be_locked_again_and_staff_hear_of_it_again()
    {
        var (id, driver) = await ArrivedAsync();
        await LockAsync(id, driver);
        await RenewAsync(id);
        await LockAsync(id, driver);

        Assert.Equal(["CodeLocked", "CodeLocked"], (await _host.EventsAsync(id, "attention_needed")).Select(told => told.GetProperty("reason").GetString()));
        // Also a code that nobody typed wrong can be renewed, for a rider who lost it to somebody.
        await RenewAsync(id);
        var last = await RenewAsync(id);
        Assert.Equal(last.Code, await _host.CodeOfAsync(id));
        Assert.EndsWith("was_locked=>false", (await EntriesAsync(id))[^1], StringComparison.Ordinal);
    }

    /// <summary>A trip that another version of the server accepted has no code, and a code can come from another key.</summary>
    [Theory]
    [InlineData("DELETE FROM trips.trip_codes")]
    [InlineData("UPDATE trips.trip_codes SET sealed = 'Q2ZESjg'")]
    public async Task A_trip_without_a_code_that_can_be_read_gets_one(string fault)
    {
        var (id, driver) = await ArrivedAsync();
        await _host.QueryAsync<int>($"{fault} WHERE trip_id = '{id}' RETURNING 1");

        var none = await OpenAsync(id);
        Assert.Equal((null, 0), (none.Code, none.AttemptsLeft));

        var renewed = await RenewAsync(id);
        Assert.Equal(
            [$"trips.trip_code.opened trip {Sara.AccountId} readable=>false", $"trips.trip_code.renewed trip {Sara.AccountId} was_locked=>true"], await EntriesAsync(id));
        Assert.Equal("200", AppUser.Short(await StepAsync(driver, id, "start", new { code = renewed.Code })));
    }

    [Fact]
    public async Task Without_its_entry_nobody_gets_a_code_and_the_old_one_still_counts()
    {
        var (id, driver) = await ArrivedAsync();
        var code = await _host.CodeOfAsync(id);
        await _host.QueryAsync<int>(
            "ALTER TABLE trips.outbox_events ADD CONSTRAINT no_entry CHECK (type <> 'trips.audit.recorded.v1') NOT VALID; SELECT 1");
        try
        {
            StaffTripCode? given = null;
            Assert.NotNull(await Record.ExceptionAsync(async () => given = await OpenAsync(id)));
            Assert.NotNull(await Record.ExceptionAsync(async () => given = await RenewAsync(id)));
            Assert.Null(given);
        }
        finally
        {
            await _host.QueryAsync<int>("ALTER TABLE trips.outbox_events DROP CONSTRAINT no_entry; SELECT 1");
        }

        Assert.Equal(1, Assert.Single(await _host.QueryAsync<long>($"SELECT count(*) FROM trips.trip_codes WHERE trip_id = '{id}'")));
        Assert.Equal("200", AppUser.Short(await StepAsync(driver, id, "start", new { code })));
    }

    [Fact]
    public async Task The_reader_of_the_audit_log_finds_both_acts_by_their_name_and_no_digit()
    {
        await _host.SetAsync("cfg.trip.code_length", "6");
        _host.Digits.Next("730582", "730591");
        var (id, _) = await ArrivedAsync();
        await OpenAsync(id);
        await RenewAsync(id);
        await EventHost.WaitUntilAsync(async () => Assert.Single(await _host.QueryAsync<long>(
            $"SELECT count(*) FROM support.audit_entries WHERE subject_id = '{id}'")) == 2);

        foreach (var act in (string[])["trips.trip_code.opened", "trips.trip_code.renewed"])
        {
            var page = await _host.Catalog.CallAsync<IAuditReader, AuditPage>(reader => reader.ReadAsync(
                StaffServer.Caller(Guid.NewGuid(), RoleTable.Of("Auditor")),
                new() { Action = act, SubjectKind = "trip", SubjectId = id.ToString() },
                Cancellation));
            var entry = JsonSerializer.Serialize(Assert.Single(page.Entries));
            Assert.Contains(Sara.AccountId!.Value.ToString(), entry, StringComparison.Ordinal);
            Assert.DoesNotContain((string[])["730582", "730591"], code => entry.Contains(code, StringComparison.Ordinal));
        }
    }

    private Task<StaffTripCode> OpenAsync(Guid trip) => ActAsync(trips => trips.OpenCodeAsync(Sara, trip, Cancellation));

    private Task<StaffTripCode> RenewAsync(Guid trip) => ActAsync(trips => trips.RenewCodeAsync(Sara, trip, Cancellation));

    /// <summary>An act of staff, a second after the one before, so that the entries have an order.</summary>
    private Task<StaffTripCode> ActAsync(Func<IStaffTrips, Task<StaffTripCode>> act)
    {
        _host.Clock.Advance(TimeSpan.FromSeconds(1));
        return _host.Catalog.CallAsync(act);
    }

    /// <summary>What both acts answer to somebody.</summary>
    private async Task<IReadOnlyList<string>> RefusalsAsync(Actor staff, Guid trip) =>
    [
        await _host.RefusalAsync<IStaffTrips>(trips => trips.OpenCodeAsync(staff, trip, Cancellation)),
        await _host.RefusalAsync<IStaffTrips>(trips => trips.RenewCodeAsync(staff, trip, Cancellation)),
    ];

    private async Task<(Guid Trip, AppUser Driver)> ArrivedAsync(AppUser? rider = null)
    {
        var driver = await _host.DriverAsync();
        var id = await _host.SearchAsync(rider ?? await _host.RiderAsync());
        await _host.MoveAsync(id, TripState.Arrived, await _host.AccountOfAsync(driver));
        return (id, driver);
    }

    /// <summary>The driver types wrong codes until none counts any more.</summary>
    private async Task<string> LockAsync(Guid trip, AppUser driver)
    {
        var code = await _host.CodeOfAsync(trip);
        for (var left = 4; left >= 0; left--)
        {
            Assert.Equal("422 trips.code_wrong", AppUser.Short(await StepAsync(driver, trip, "start", new { code = ChosenDigits.OtherThan(code) })));
        }

        return code;
    }

    /// <summary>The entries of the audit log about a trip, the oldest first: the act, the record, who, and what it says.</summary>
    private Task<List<string>> EntriesAsync(Guid trip) => _host.QueryAsync<string>(
        $"""
        SELECT concat_ws(' ', body ->> 'action', body ->> 'subjectKind', body ->> 'actorId', (
            SELECT string_agg(concat(change ->> 'field', '=>', change -> 'after' ->> 0), ' ') FROM jsonb_array_elements(body -> 'changes') AS change))
        FROM trips.outbox_events WHERE type = 'trips.audit.recorded.v1' AND body ->> 'subjectId' = '{trip}' ORDER BY occurred_at, body ->> 'action'
        """);
}
