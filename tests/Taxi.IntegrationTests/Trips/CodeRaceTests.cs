using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>
/// AC-20-h, AC-20-n and AC-20-q at one moment: the code, the completion and the rating of a trip. Each side gets the answer
/// that fits the order in which the two came, and the rows say the same.
/// </summary>
public sealed class CodeRaceTests(IdentityServer server) : IClassFixture<IdentityServer>, IAsyncLifetime
{
    private const string Done = "200";
    private const string Lost = "409 trips.invalid_transition";
    private const string WrongState = "trips.invalid_transition";

    private static readonly Actor Sara = CatalogCalls.StaffWith(Permissions.Trips.TripCodeView, Permissions.Trips.TripAssist);

    private TripHost _host = null!;
    private AppUser _rider = null!;
    private AppUser _driver = null!;
    private Guid _account;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _host = await StartAsync(server);
        (_rider, _driver) = (await _host.RiderAsync(), await _host.DriverAsync());
        _account = await _host.AccountOfAsync(_driver);
    }

    /// <summary>No pair of a class waited for each other for ever.</summary>
    public async ValueTask DisposeAsync()
    {
        Assert.Equal([0L], await _host.QueryAsync<long>("SELECT deadlocks FROM pg_stat_database WHERE datname = current_database()"));
        await _host.DisposeAsync();
    }

    [Fact]
    public Task The_right_code_and_a_cancellation() => RaceAsync(
        (id, code) => TypeAsync(id, code),
        async (id, _) => AppUser.Short(await StepAsync(_rider, id, "cancel", new { reason = "rider_changed_mind" })),
        [(Done, Lost, "InProgress ended sealed"), (Lost, "204", "Cancelled ended gone")]);

    [Fact]
    public Task The_right_code_and_a_new_code_of_staff() => RaceAsync(
        (id, code) => TypeAsync(id, code),
        (id, _) => RenewAsync(id),
        [(Done, WrongState, "InProgress ended sealed"), ("422 trips.code_wrong 4", "", "Arrived ended sealed, counts sealed")]);

    /// <summary>The last attempt goes, and the driver gives the trip back.</summary>
    [Fact]
    public Task A_wrong_code_that_locks_and_a_return() => RaceAsync(
        (id, code) => TypeAsync(id, ChosenDigits.OtherThan(code)),
        async (id, _) => AppUser.Short(await StepAsync(_driver, id, "cancel", new { reason = "driver_emergency" })),
        [("422 trips.code_wrong 0", "204", "Searching ended sealed told"), ("404 common.not_found", "204", "Searching ended sealed")],
        prepare: "UPDATE trips.trip_codes SET attempts_left = 1");

    [Fact]
    public Task A_new_code_of_staff_and_a_return() => RaceAsync(
        (id, _) => RenewAsync(id),
        async (id, _) => AppUser.Short(await StepAsync(_driver, id, "cancel", new { reason = "driver_emergency" })),
        [("", "204", "Searching ended sealed, ended sealed"), (WrongState, "204", "Searching ended sealed")]);

    [Fact]
    public Task Two_starts_with_the_right_code() => RaceAsync(
        (id, code) => TypeAsync(id, code),
        (id, code) => TypeAsync(id, code),
        [(Done, Lost, "InProgress ended sealed"), (Lost, Done, "InProgress ended sealed")]);

    [Fact]
    public async Task Two_ratings_of_one_trip()
    {
        var ends = new HashSet<string>();
        for (var number = 0; number < Races.Count; number++)
        {
            var id = await InAsync(TripState.Completed);
            var (first, second) = await Races.MeetAsync(server, number, Races.HoldOf(id), () => RateAsync(id, 1), () => RateAsync(id, 5));

            Assert.Equal([Done, "409 trips.already_rated"], new[] { first, second }.Order(StringComparer.Ordinal));
            Assert.Equal([first == Done ? 1 : 5], await _host.QueryAsync<int>($"SELECT stars FROM trips.ratings WHERE trip_id = '{id}'"));
            ends.Add(first);
        }

        Assert.Equal(2, ends.Count);

        async Task<string> RateAsync(Guid id, int stars) => AppUser.Short(await StepAsync(_rider, id, "rating", new { stars }));
    }

    [Fact]
    public async Task A_completion_by_the_driver_and_one_by_staff()
    {
        var ends = new HashSet<(string, string)>();
        for (var number = 0; number < Races.Count; number++)
        {
            var id = await InAsync(TripState.AwaitingPayment);

            ends.Add(await Races.MeetAsync(
                server, number, Races.HoldOf(id),
                async () => AppUser.Short(await _driver.PostOnceAsync(
                    $"{Address}/{id}/cash-payment", Guid.NewGuid(), new { received = new { amount = "380", currency = "SYP" } })),
                () => _host.RefusalAsync<IStaffTrips>(trips => trips.ConfirmCashAsync(Sara, id, new(new(380, "SYP")), "هاتف معطل", Cancellation))));

            Assert.Single(await _host.EventsAsync(id, "completed"));
        }

        Assert.Equal([(Done, WrongState), (Lost, "")], ends.Order());
        // Every completion of this class has its number, and there is no gap.
        Assert.Equal(
            [true],
            await _host.QueryAsync<bool>(
                """
                SELECT count(*) = count(DISTINCT invoice_number) AND min(invoice_number) = 1 AND max(invoice_number) = count(*)
                FROM trips.trips WHERE state = 'Completed'
                """));
    }

    /// <summary>A hundred meetings of a driver who waits at the pickup point with somebody else.</summary>
    /// <param name="first">One side, with the trip and its code.</param>
    /// <param name="second">The other side.</param>
    /// <param name="ends">Every end that can be: both answers, and the state with its codes. Each comes at least once.</param>
    /// <param name="prepare">What happens to the code before, or null.</param>
    private async Task RaceAsync(
        Func<Guid, string, Task<string>> first, Func<Guid, string, Task<string>> second,
        IReadOnlyList<(string First, string Second, string Rows)> ends, string? prepare = null)
    {
        var seen = new HashSet<(string, string, string)>();
        for (var number = 0; number < Races.Count; number++)
        {
            var id = await InAsync(TripState.Arrived);
            var code = await _host.CodeOfAsync(id);
            if (prepare is not null)
            {
                await _host.QueryAsync<int>($"{prepare} WHERE trip_id = '{id}' RETURNING 1");
            }

            var end = await Races.MeetAsync(server, number, Races.HoldOf(id), () => first(id, code), () => second(id, code));

            seen.Add((end.First, end.Second, Assert.Single(await _host.QueryAsync<string>(
                $"""
                SELECT concat(trip.state, ' ', (
                    SELECT string_agg(concat(CASE WHEN ended_at IS NULL THEN 'counts' ELSE 'ended' END, CASE WHEN sealed IS NULL THEN ' gone' ELSE ' sealed' END), ', ' ORDER BY number)
                    FROM trips.trip_codes WHERE trip_id = trip.id),
                    (SELECT ' told' FROM trips.outbox_events WHERE ordering_key = '{id}' AND type = 'trips.trip.attention_needed.v1'))
                FROM trips.trips AS trip WHERE id = '{id}'
                """))));
            // Both are free for the next race.
            await _host.MoveAsync(id, (await TripRows.ReadAsync(_host.Host, id)).State == TripState.InProgress ? TripState.Completed : TripState.Cancelled, _account);
        }

        Assert.Equal(ends.Order(), seen.Order());
    }

    private async Task<Guid> InAsync(TripState state)
    {
        var id = await TripRows.SearchAsync(_host.Host, _host.Clock.GetUtcNow(), rider: await _host.AccountOfAsync(_rider));
        await _host.MoveAsync(id, state, _account);
        return id;
    }

    private async Task<string> TypeAsync(Guid trip, string code)
    {
        var answer = await StepAsync(_driver, trip, "start", new { code });
        return $"{AppUser.Short(answer)} {answer.Member("attemptsLeft")}".Trim();
    }

    private Task<string> RenewAsync(Guid trip) => _host.RefusalAsync<IStaffTrips>(trips => trips.RenewCodeAsync(Sara, trip, Cancellation));
}
