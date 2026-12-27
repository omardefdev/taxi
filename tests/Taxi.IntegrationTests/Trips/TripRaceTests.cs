using System.Net;
using Npgsql;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>
/// AC-16-t: a hundred races each. A lock that both sides need holds them until both have read what they decide
/// on and wait for each other, so that they meet every time and not only on a slow computer. Each side comes
/// first in every second race.
/// </summary>
public sealed class TripRaceTests(IdentityServer server) : IClassFixture<IdentityServer>, IAsyncLifetime
{
    private const int Races = 100;
    private const string Lost = "409 trips.invalid_transition";

    private TripHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await StartAsync(server);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task A_rider_who_cancels_and_a_driver_who_accepts_never_both_win()
    {
        var (person, vehicle) = (await _host.RiderAsync(), await _host.AddVehicleAsync());
        var rider = await _host.AccountOfAsync(person);
        var ends = new List<(string Cancelled, AcceptOutcome Accepted)>();
        for (var number = 0; number < Races; number++)
        {
            var id = await TripRows.SearchAsync(_host.Host, _host.Clock.GetUtcNow(), rider: rider);

            var end = await MeetAsync(
                number, HoldOf(id),
                async () => AppUser.Short(await StepAsync(person, id, "cancel", new { reason = "rider_changed_mind" })),
                () => _host.AcceptAsync(id, Guid.NewGuid(), vehicle));

            ends.Add(end);
            var isCancelled = end.First == "204";
            Assert.Equal(isCancelled ? ("204", AcceptOutcome.NotSearching) : (Lost, AcceptOutcome.Done), end);
            Assert.Equal(isCancelled ? TripState.Cancelled : TripState.Accepted, (await TripRows.ReadAsync(_host.Host, id)).State);
            Assert.Equal([isCancelled ? "trips.trip.cancelled.v1" : "trips.trip.accepted.v1"], await ToldAfterAsync(id, 2));
        }

        // Each side won, or the test would show one order only.
        Assert.Equal(2, ends.Distinct().Count());
    }

    [Fact]
    public async Task Two_ends_of_one_ride_are_one()
    {
        var chauffeur = await _host.DriverAsync();
        var driver = await _host.AccountOfAsync(chauffeur);
        for (var number = 0; number < Races; number++)
        {
            var id = await TripRows.SearchAsync(_host.Host, _host.Clock.GetUtcNow(), fareRule: _host.Rule);
            await _host.MoveAsync(id, TripState.InProgress, driver);

            var (first, second) = await MeetAsync(
                number, HoldOf(id), async () => AppUser.Short(await StepAsync(chauffeur, id, "end")), async () => AppUser.Short(await StepAsync(chauffeur, id, "end")));

            Assert.Equal(["200", Lost], new[] { first, second }.Order(StringComparer.Ordinal));
            Assert.Equal(["trips.trip.ended.v1"], await ToldAfterAsync(id, 5));
            // The driver is free for the next race.
            var fare = (await TripRows.ReadAsync(_host.Host, id)).FinalFare!.Value;
            await TripRows.TakeAsync(
                _host.Host, id, new CompleteAct { Actor = TripActor.Driver(driver), At = _host.Clock.GetUtcNow(), Cash = new(new(fare, "SYP")) });
        }
    }

    [Fact]
    public async Task Two_confirmations_with_two_keys_are_one_payment()
    {
        var chauffeur = await _host.DriverAsync();
        var driver = await _host.AccountOfAsync(chauffeur);
        for (var number = 0; number < Races; number++)
        {
            var id = await TripRows.SearchAsync(_host.Host, _host.Clock.GetUtcNow());
            await _host.MoveAsync(id, TripState.AwaitingPayment, driver);

            var (first, second) = await MeetAsync(number, HoldOf(id), () => ConfirmAsync(id), () => ConfirmAsync(id));

            Assert.Equal(["200", Lost], new[] { first, second }.Order(StringComparer.Ordinal));
            Assert.Equal(["trips.trip.completed.v1"], await ToldAfterAsync(id, 6));
        }

        await EventHost.WaitUntilAsync(async () => Assert.Single(await _host.QueryAsync<long>(
            "SELECT count(*) FROM trips.outbox_events WHERE type = 'trips.trip.completed.v1' AND handled_at IS NULL")) == 0);
        Assert.Equal(
            [$"{Races} {Races}"],
            await _host.QueryAsync<string>($"SELECT count(*) || ' ' || count(DISTINCT trip_id) FROM payments.payments WHERE driver_id = '{driver}'"));

        async Task<string> ConfirmAsync(Guid id) => AppUser.Short(await chauffeur.PostOnceAsync(
            $"{Address}/{id}/cash-payment", Guid.NewGuid(), new { received = new { amount = "380", currency = "SYP" } }));
    }

    [Fact]
    public async Task Two_requests_of_one_rider_with_two_keys_are_one_trip()
    {
        var person = await _host.RiderAsync();
        var rider = await _host.AccountOfAsync(person);
        for (var number = 0; number < Races; number++)
        {
            var (one, two) = (await _host.EstimateAsync(person), await _host.EstimateAsync(person));

            var (first, second) = await MeetAsync(
                number, $"SELECT pg_advisory_xact_lock(hashtextextended('trips.trips {rider}', 0))", () => RequestAsync(person, one), () => RequestAsync(person, two));

            Assert.Equal(["201", "409 trips.active_trip_exists"], new[] { AppUser.Short(first), AppUser.Short(second) }.Order(StringComparer.Ordinal));
            Assert.Equal(number + 1, await _host.CountAsync(person));
            var id = (first.Status == HttpStatusCode.Created ? first : second).Json.GetProperty("id").GetGuid();
            Assert.Equal(["trips.trip.search_started.v1"], await ToldAfterAsync(id, 0));
            await _host.MoveAsync(id, TripState.Cancelled, Guid.Empty);
            // A rider creates ten trips in an hour.
            await _host.AdvanceAsync(TimeSpan.FromMinutes(7), person);
        }
    }

    [Fact]
    public async Task A_driver_whom_two_trips_want_gets_one()
    {
        var vehicle = await _host.AddVehicleAsync();
        for (var number = 0; number < Races; number++)
        {
            var (driver, now) = (Guid.NewGuid(), _host.Clock.GetUtcNow());
            var (one, two) = (await TripRows.SearchAsync(_host.Host, now), await TripRows.SearchAsync(_host.Host, now));

            var (first, second) = await MeetAsync(
                number, HoldOf(one, two), () => _host.AcceptAsync(one, driver, vehicle), () => _host.AcceptAsync(two, driver, vehicle));

            Assert.Equal([AcceptOutcome.Done, AcceptOutcome.DriverHoldsAnotherTrip], new[] { first, second }.Order());
            var (won, lost) = first == AcceptOutcome.Done ? (one, two) : (two, one);
            Assert.Equal([won], await _host.QueryAsync<Guid>($"SELECT id FROM trips.trips WHERE driver_id = '{driver}'"));
            // The other trip searches on, as if nobody had asked.
            Assert.Equal((TripState.Searching, 2), await StateOfAsync(lost));
            Assert.Equal((1, 0), ((await ToldAfterAsync(won, 2)).Count, (await ToldAfterAsync(lost, 2)).Count));
        }
    }

    private static string HoldOf(params Guid[] trips) =>
        $"SELECT 1 FROM trips.trips WHERE id IN ({string.Join(", ", trips.Select(id => $"'{id}'"))}) FOR UPDATE";

    /// <summary>Lets two sides meet at a lock that the test holds, until both of them wait.</summary>
    /// <param name="number">The number of the race. It says who comes first.</param>
    /// <param name="hold">Takes the lock.</param>
    /// <param name="first">One side.</param>
    /// <param name="second">The other side.</param>
    private async Task<(TFirst First, TSecond Second)> MeetAsync<TFirst, TSecond>(
        int number, string hold, Func<Task<TFirst>> first, Func<Task<TSecond>> second)
    {
        await using var connection = await DatabasePools.Of(server.Connection).OpenConnectionAsync(Cancellation);
        await using var holder = await connection.BeginTransactionAsync(Cancellation);
        await RunAsync(hold);
        Task<TFirst>? one = null;
        Task<TSecond>? two = null;
        for (var waiting = 1; waiting <= 2; waiting++)
        {
            if (waiting == 1 == (number % 2 == 0))
            {
                one = first();
            }
            else
            {
                two = second();
            }

            await RunAsync(Until(waiting));
        }

        await holder.RollbackAsync(Cancellation);
        return (await one!, await two!);

        async Task RunAsync(string sql)
        {
            await using var command = new NpgsqlCommand(sql, connection, holder);
            await command.ExecuteNonQueryAsync(Cancellation);
        }
    }

    /// <summary>
    /// Waits inside the database until so many of its connections wait for a lock. A race waits
    /// twice, and the pauses of a test would take longer than the races.
    /// </summary>
    private static string Until(int waiting) =>
        $"""
        DO $$
        BEGIN
            FOR turn IN 1..5000 LOOP
                PERFORM pg_stat_clear_snapshot();
                IF (SELECT count(*) FROM pg_stat_activity WHERE datname = current_database() AND wait_event_type = 'Lock') >= {waiting} THEN
                    RETURN;
                END IF;
                PERFORM pg_sleep(0.002);
            END LOOP;
            RAISE EXCEPTION 'The two sides did not meet.';
        END $$
        """;

    /// <summary>What the changes of a trip after this version told the other modules.</summary>
    private Task<List<string>> ToldAfterAsync(Guid trip, long version) => _host.QueryAsync<string>(
        $"SELECT type FROM trips.outbox_events WHERE ordering_key = '{trip}' AND sequence > {version} AND type LIKE 'trips.trip.%'");

    private async Task<(TripState State, long Rows)> StateOfAsync(Guid trip) => (
        (await TripRows.ReadAsync(_host.Host, trip)).State,
        Assert.Single(await _host.QueryAsync<long>($"SELECT count(*) FROM trips.trip_events WHERE trip_id = '{trip}'")));
}
