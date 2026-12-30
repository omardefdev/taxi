using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.IntegrationTests.Tracking;
using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>PLAN-21 section 3.16: the end of a ride meets another end, and a batch of its driver, a hundred times each.</summary>
public sealed class RideEndRaceTests(IdentityServer server) : IClassFixture<IdentityServer>, IAsyncLifetime
{
    private readonly PlayedRoads _roads = new();
    private TripHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _host = await StartAsync(server);
        _host.Catalog.Maps.Routes.Reply = _roads.ReplyAsync;
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task Of_the_driver_and_the_staff_one_ends_the_ride()
    {
        var staff = CatalogCalls.StaffWith(Permissions.Trips.TripAssist);
        var driver = await _host.DriverAsync();
        var account = await _host.AccountOfAsync(driver);
        var ends = new List<bool>();
        for (var number = 0; number < Races.Count; number++)
        {
            var trip = await RideAsync(driver, account);

            var (byDriver, byStaff) = await Races.MeetAsync(
                server, number, Races.HoldOf(trip),
                () => StepAsync(driver, trip, "end"),
                () => _host.RefusalAsync<IStaffTrips>(trips => trips.EndAsync(staff, trip, "الهاتف معطل", Cancellation)));

            var isDriver = AppUser.Short(byDriver) == "200";
            ends.Add(isDriver);
            Assert.Equal(isDriver ? ("200", "trips.invalid_transition") : ("409 trips.invalid_transition", ""), (AppUser.Short(byDriver), byStaff));
            var ended = await TripRows.ReadAsync(_host.Host, trip);
            Assert.Equal((TripState.AwaitingPayment, 10_000, DistanceMethod.Matched, 40), (ended.State, ended.FinalMetres, ended.DistanceMethod, ended.TracePoints));
            Assert.Equal([isDriver ? "Driver" : "Staff"], await _host.QueryAsync<string>($"SELECT actor_kind FROM trips.trip_events WHERE trip_id = '{trip}' AND step = 'End'"));
            Assert.Single(await _host.EventsAsync(trip, "ended"));
            await PayAsync(trip, account);
        }

        // Each side won, or the test would show one order only.
        Assert.Equal(2, ends.Distinct().Count());
    }

    /// <summary>
    /// Both wait for the table of the points. The batch brings the last 125 metres: a ride that ends with it is so much
    /// longer, and staff read them in either case.
    /// </summary>
    [Fact]
    public async Task A_batch_that_arrives_with_the_end_counts_whole_or_not_at_all()
    {
        var driver = await _host.DriverAsync();
        var account = await _host.AccountOfAsync(driver);
        var counted = new List<int?>();
        for (var number = 0; number < Races.Count; number++)
        {
            var trip = await RideAsync(driver, account);
            var now = _host.Clock.GetUtcNow();
            var batch = Points.BatchOf(now, Enumerable.Range(1, 5).Select(step =>
            {
                var (point, place) = (Points.Point(now.AddSeconds(2 * (step - 5))), FromPickup(9_999.5 + (step * 25)));
                point["place"] = new System.Text.Json.Nodes.JsonObject { ["lat"] = place.Lat, ["lng"] = place.Lng };
                return point;
            }));

            var (end, sent) = await Races.MeetAsync(
                server, number, "LOCK TABLE tracking.location_pings IN ACCESS EXCLUSIVE MODE",
                () => StepAsync(driver, trip, "end"), () => driver.SendAndCountAsync(batch));

            Assert.Equal(("200", "5 0"), (AppUser.Short(end), sent));
            var ended = await TripRows.ReadAsync(_host.Host, trip);
            Assert.Contains((ended.TracePoints, ended.FinalMetres), new (int?, int?)[] { (40, 10_000), (45, 10_125) });
            counted.Add(ended.TracePoints);
            Assert.Equal(ended.FinalMetres, end.Json.GetProperty("finalFare").GetProperty("distanceMetres").GetInt32());
            Assert.Equal(45, (await _host.Catalog.CallAsync<IStaffTrips, StaffTripTrace>(
                trips => trips.OpenTraceAsync(CatalogCalls.StaffWith(Permissions.Tracking.TrackView), trip, Cancellation))).Points.Count);
            await PayAsync(trip, account);
        }

        TestContext.Current.TestOutputHelper?.WriteLine($"with the batch: {counted.Count(points => points == 45)}");
    }

    /// <summary>A ride of 16 minutes and 10 km, whose last point is some seconds old.</summary>
    private async Task<Guid> RideAsync(AppUser driver, Guid account)
    {
        var trip = await TripRows.SearchAsync(_host.Host, _host.Clock.GetUtcNow(), fareRule: _host.Rule);
        await _host.MoveAsync(trip, TripState.InProgress, account);
        await _host.AdvanceAsync(TimeSpan.FromMinutes(16) - TimeSpan.FromSeconds(10), driver);
        await _host.DriveAsync(driver, metres: 9_999.5, steps: 39, secondsApart: 20);
        _host.Clock.Advance(TimeSpan.FromSeconds(10));
        return trip;
    }

    /// <summary>The driver is free for the next race.</summary>
    private async Task PayAsync(Guid trip, Guid account)
    {
        var fare = (await TripRows.ReadAsync(_host.Host, trip)).FinalFare!.Value;
        await TripRows.TakeAsync(_host.Host, trip, new CompleteAct { Actor = TripActor.Driver(account), At = _host.Clock.GetUtcNow(), Cash = new(new(fare, "SYP")) });
    }
}
