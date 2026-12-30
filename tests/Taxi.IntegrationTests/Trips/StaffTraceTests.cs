using System.Globalization;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Staff;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Tracking.Application;
using Taxi.Modules.Tracking.Domain;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;
using Taxi.Shared.Tracking;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>AC-21-r: staff read the way of a ride, before its compaction and after it (PLAN-21 section 3.14).</summary>
public sealed class StaffTraceTests(IdentityServer server) : IClassFixture<IdentityServer>, IAsyncLifetime
{
    private const string WrongState = "trips.invalid_transition";
    private const string NotAllowed = "common.permission_denied";

    private static readonly Actor Staff = CatalogCalls.StaffWith(Permissions.Tracking.TrackView);

    private readonly PlayedRoads _roads = new();
    private TripHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await StartAsync(server);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Theory]
    [InlineData("SystemAdmin", true)]
    [InlineData("OperationsSupervisor", true)]
    [InlineData("Accountant", false)]
    [InlineData("CustomerService", true)]
    [InlineData("Auditor", true)]
    public async Task Each_role_may_do_what_the_file_of_the_roles_says(string role, bool reads)
    {
        var actor = CatalogCalls.StaffWith([.. RoleTable.Of(role)]);
        // The same answer for a trip that nobody knows: the permission comes first.
        Assert.Equal(reads ? "common.not_found" : NotAllowed, await RefusalAsync(actor, Guid.NewGuid()));
        Assert.Equal(reads ? "" : NotAllowed, await RefusalAsync(actor, await InAsync(TripState.Completed)));
    }

    [Theory]
    [InlineData(TripState.Searching, WrongState)]
    [InlineData(TripState.Accepted, WrongState)]
    [InlineData(TripState.Arrived, WrongState)]
    [InlineData(TripState.InProgress, WrongState)]
    [InlineData(TripState.AwaitingPayment, "")]
    [InlineData(TripState.Completed, "")]
    [InlineData(TripState.NoDriverFound, WrongState)]
    [InlineData(TripState.Cancelled, WrongState)]
    public async Task A_trace_is_there_when_the_ride_has_ended(TripState state, string expected)
    {
        var trip = await InAsync(state);
        Assert.Equal(expected, await RefusalAsync(Staff, trip));
        // The one permission is what it takes, and every other one is not enough.
        Assert.Equal(NotAllowed, await RefusalAsync(CatalogCalls.Without(Permissions.Tracking.TrackView), trip));
        // It changes nothing and writes no entry.
        Assert.Equal([0L], await _host.QueryAsync<long>($"SELECT count(*) FROM trips.outbox_events WHERE type = 'trips.audit.recorded.v1' AND body ->> 'subjectId' = '{trip}'"));
    }

    /// <summary>
    /// C-10/AC-1 and C-10/BR-4. The ride goes over the last midnight of March, so its points stand in two months: first both
    /// are raw, then one is compacted, and then both are.
    /// </summary>
    [Fact]
    public async Task A_ride_of_31_days_ago_has_the_same_trace_before_its_compaction_and_after_it()
    {
        var start = new DateTimeOffset(2027, 3, 31, 23, 50, 0, TimeSpan.Zero);
        _host.Clock.Advance(start - _host.Clock.GetUtcNow());
        await _host.Catalog.CallAsync<MonthsAhead, int>(round => round.RunAsync(Cancellation));
        _host.Catalog.Answer(10_000, 960);
        var driver = await _host.DriverAsync();
        var trip = await _host.SearchAsync(await _host.RiderAsync());
        var startedAt = (await _host.MoveAsync(trip, TripState.InProgress, await _host.AccountOfAsync(driver))).StartedAt!.Value;
        _host.Catalog.Maps.Routes.Reply = _roads.ReplyAsync;
        _roads.MatchedMetres = 9_876;
        await _host.AdvanceAsync(startedAt.AddMinutes(20) - _host.Clock.GetUtcNow(), driver);
        await _host.DriveAsync(driver, metres: 9_000);
        await _host.SendPlaceAsync(driver, FromPickup(50_000), age: TimeSpan.FromSeconds(402), isMock: true);
        var ended = await StepAsync(driver, trip, "end");
        Assert.Equal(System.Net.HttpStatusCode.OK, ended.Status);
        // One point of the ride arrives after its end, between two others, and one of the time after the ride.
        await _host.SendPlaceAsync(driver, FromPickup(4_525), age: TimeSpan.FromSeconds(447));
        await _host.AdvanceAsync(TimeSpan.FromSeconds(30), driver);
        await _host.SendPlaceAsync(driver, FromPickup(9_100));

        var raw = await TraceAsync(trip);

        Assert.Equal((182, 181), (raw.Points.Count, raw.TracePoints));
        Assert.Equal(
            (DistanceMethod.Matched, 9_876, 9_876, 90, 181, 0, 380m),
            (raw.Method, raw.Metres, raw.MatchedMetres, raw.MatchConfidence, raw.CleanedPoints, raw.BridgedGaps, raw.EstimatedFare.Amount));
        Assert.InRange(raw.CleanedMetres!.Value, 8_999, 9_001);
        Assert.Equal(ended.Json.GetProperty("finalFare").GetProperty("total").GetProperty("amount").GetString(), raw.FinalFare.Amount.ToString("F2", CultureInfo.InvariantCulture));
        Assert.Equal((startedAt, startedAt.AddMinutes(20)), (raw.StartedAt, raw.EndedAt));
        Assert.Equal(raw.Points.Select(point => point.At).Order(), raw.Points.Select(point => point.At));
        Assert.Equal(FromPickup(0), raw.Points[0].Place);
        Assert.Equal(FromPickup(9_000), raw.Points[^1].Place);
        Assert.Contains(raw.Points, point => point.Place == FromPickup(4_525));
        Assert.DoesNotContain(raw.Points, point => point.Place == FromPickup(50_000) || point.Place == FromPickup(9_100));

        // More than thirty days after the last day of March, and then of April.
        foreach (var (night, month, left) in ((DateTimeOffset, string, long)[])
            [(new(2027, 5, 1, 22, 30, 0, TimeSpan.Zero), "location_pings_2027_03", 1), (new(2027, 6, 1, 22, 30, 0, TimeSpan.Zero), "location_pings_2027_04", 0)])
        {
            _host.Clock.Advance(night - _host.Clock.GetUtcNow());
            var runs = await _host.Catalog.CallAsync<Compaction, IReadOnlyList<CompactionRun>>(round => round.RunAsync(Cancellation));
            Assert.Equal(CompactionResult.Compacted, Assert.Single(runs, run => run.Partition == month).Result);
            Assert.Equal([left > 0], await _host.QueryAsync<bool>($"SELECT count(*) > 0 FROM tracking.location_pings WHERE driver_id = '{await _host.AccountOfAsync(driver)}'"));

            var kept = await TraceAsync(trip);
            Assert.Equal(Write(raw), Write(kept));
            Assert.Equal((raw.TracePoints, raw.Metres, raw.FinalFare), (kept.TracePoints, kept.Metres, kept.FinalFare));

            // The measurement of a fare reads through the same reader.
            var account = await _host.AccountOfAsync(driver);
            var measured = await _host.Catalog.CallAsync<IDriverTraces, MeasuredDistance>(
                traces => traces.MeasureAsync(account, raw.StartedAt, raw.EndedAt, Cancellation));
            Assert.Equal((182, 9_876), (measured.TracePoints, measured.Metres));
        }
    }

    [Fact]
    public async Task A_ride_without_a_point_has_an_empty_trace_and_no_numbers_of_a_way()
    {
        var driver = await _host.DriverAsync();
        var trip = await _host.SearchAsync(await _host.RiderAsync());
        await _host.MoveAsync(trip, TripState.InProgress, await _host.AccountOfAsync(driver));
        await StepAsync(driver, trip, "end");

        var trace = await TraceAsync(trip);

        Assert.Empty(trace.Points);
        Assert.Equal(
            (DistanceMethod.Planned, 10_000, null, null, null, 0),
            (trace.Method, trace.Metres, trace.MatchedMetres, trace.CleanedMetres, trace.MatchConfidence, trace.TracePoints));
    }

    private static List<string> Write(StaffTripTrace trace) =>
        [.. trace.Points.Select(point => string.Create(CultureInfo.InvariantCulture, $"{point.At:O} {point.Place.Lat} {point.Place.Lng}"))];

    private Task<StaffTripTrace> TraceAsync(Guid trip) =>
        _host.Catalog.CallAsync<IStaffTrips, StaffTripTrace>(trips => trips.OpenTraceAsync(Staff, trip, Cancellation));

    private Task<string> RefusalAsync(Actor actor, Guid trip) => _host.RefusalAsync<IStaffTrips>(trips => trips.OpenTraceAsync(actor, trip, Cancellation));

    private async Task<Guid> InAsync(TripState state)
    {
        var trip = await _host.SearchAsync(await _host.RiderAsync());
        await _host.MoveAsync(trip, state, Guid.NewGuid());
        return trip;
    }
}
