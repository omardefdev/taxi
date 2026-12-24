using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>AC-11-m: the routes that another module gets.</summary>
public sealed class RouteTests : IAsyncLifetime
{
    private static readonly GeoPoint University = new(33.51081, 36.28374);
    private static readonly GeoPoint Garage = new(33.52983, 36.32512);
    private static readonly GeoPoint Square = new(33.5201, 36.26752);
    private static readonly GeoPoint Hospital = new(33.54718, 36.3066);
    private static readonly GeoPoint Market = new(33.50938, 36.3058);
    private static readonly GeoPoint Desert = new(33.9, 38.9);

    private PlayedMaps _maps = null!;
    private TaxiHost _host = null!;

    public async ValueTask InitializeAsync()
    {
        _maps = await PlayedMaps.StartAsync();
        _host = _maps.Host();
    }

    public async ValueTask DisposeAsync()
    {
        await _host.DisposeAsync();
        await _maps.DisposeAsync();
    }

    [Fact]
    public async Task A_route_of_two_places_has_its_metres_its_seconds_and_its_line()
    {
        _maps.Routes.Reply = PlayedMapService.Recorded("route.json");

        var answer = await FindAsync(University, Garage);

        Assert.Equal(RouteOutcome.Found, answer.Outcome);
        Assert.Equal((6736, 532), (answer.Route!.DistanceMetres, answer.Route.DurationSeconds));
        var line = RouteLine.Read(answer.Route.Line);
        Assert.InRange(line[0].MetresTo(University), 0, 100);
        Assert.InRange(line[^1].MetresTo(Garage), 0, 100);
        // The same text under every culture: the longitude first, a point, and Western digits.
        Assert.Equal(
            ["/route/v1/driving/36.283740,33.510810;36.325120,33.529830?overview=full&geometries=polyline6&skip_waypoints=true&radiuses=1000;1000"],
            _maps.Routes.Questions);
    }

    [Fact]
    public async Task A_route_of_five_places_is_one_way_and_a_part_of_a_metre_or_a_second_counts_as_a_whole_one()
    {
        _maps.Routes.Reply = PlayedMapService.Recorded("route-of-five.json");

        var answer = await FindAsync(University, Square, Hospital, Garage, Market);

        Assert.Equal((20511, 1881), (answer.Route!.DistanceMetres, answer.Route.DurationSeconds));
        var line = RouteLine.Read(answer.Route.Line);
        Assert.All([University, Square, Hospital, Garage, Market], place => Assert.True(line.Min(place.MetresTo) < 150));
        Assert.EndsWith("&radiuses=1000;1000;1000;1000;1000", Assert.Single(_maps.Routes.Questions), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("no-route.json")]
    [InlineData("no-segment.json")]
    public async Task Places_without_a_connection_and_a_place_too_far_from_a_road_have_no_road(string answer)
    {
        _maps.Routes.Reply = PlayedMapService.Recorded(answer, HttpStatusCode.BadRequest);

        Assert.Equal(RouteOutcome.NoRoad, (await FindAsync(University, Desert)).Outcome);
        Assert.Empty(_maps.Warnings());
    }

    [Fact]
    public async Task The_travel_times_of_100_vehicles_are_one_question()
    {
        _maps.Routes.Reply = PlayedMapService.Recorded("table-of-100.json");
        var departures = Enumerable.Range(0, 100).Select(index => new GeoPoint(33.48 + (0.007 * (index / 10)), 36.24 + (0.009 * (index % 10)))).ToList();

        var times = await FindTimesAsync(departures, Garage);

        Assert.True(times.IsAvailable);
        Assert.Equal(100, times.FromEach.Count);
        Assert.Equal((new TravelTime(852, 12119), new TravelTime(333, 3351)), (times.FromEach[0], times.FromEach[99]));
        var question = Assert.Single(_maps.Routes.Questions);
        Assert.StartsWith("/table/v1/driving/36.240000,33.480000;36.249000,33.480000;", question, StringComparison.Ordinal);
        Assert.Contains(";36.325120,33.529830?sources=0;1;2;", question, StringComparison.Ordinal);
        // No radius for a departure, and one for the arrival.
        Assert.EndsWith(
            ";98;99&destinations=100&annotations=duration,distance&skip_waypoints=true&radiuses=" + new string(';', 100) + "1000",
            question, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_departure_far_from_a_road_gets_its_time_and_one_without_a_road_does_not_hurt_the_others()
    {
        _maps.Routes.Reply = PlayedMapService.Recorded("table.json");
        Assert.Equal([new(532, 6736), new(521, 7013), new(15498, 272907)], (await FindTimesAsync([University, Square, Desert], Garage)).FromEach);

        _maps.Routes.Reply = PlayedMapService.Recorded("table-with-a-gap.json");
        Assert.Equal([new(532, 6736), null, new(15498, 272907)], (await FindTimesAsync([University, Square, Desert], Garage)).FromEach);
        Assert.Empty(_maps.Warnings());
    }

    [Fact]
    public async Task An_arrival_too_far_from_a_road_is_no_road_for_every_departure()
    {
        _maps.Routes.Reply = PlayedMapService.Recorded("no-segment.json", HttpStatusCode.BadRequest);

        var times = await FindTimesAsync([University, Garage], Desert);

        Assert.True(times.IsAvailable);
        Assert.Equal([null, null], times.FromEach);
    }

    [Theory]
    [InlineData("""{"code":"Ok","durations":[[1]],"distances":[[1]]}""")]
    [InlineData("""{"code":"Ok","durations":[[1],[1]]}""")]
    [InlineData("""{"code":"Ok","durations":[[1],[1]],"distances":[[1],[null]]}""")]
    [InlineData("""{"code":"Ok","durations":[[1],[1]],"distances":[[1],[1,2]]}""")]
    [InlineData("""{"code":"Ok","durations":[[1],[-1]],"distances":[[1],[1]]}""")]
    [InlineData("""{"code":"Ok","durations":[[1],["1"]],"distances":[[1],[1]]}""")]
    [InlineData("""{"code":"TooBig"}""")]
    [InlineData("")]
    public async Task Travel_times_that_cannot_be_read_are_not_available(string body)
    {
        _maps.Routes.Reply = PlayedMapService.Body(HttpStatusCode.OK, body);

        var times = await FindTimesAsync([University, Garage], Market);

        Assert.False(times.IsAvailable);
        Assert.Empty(times.FromEach);
        Assert.Equal(["Warning Routes UnreadableAnswer 200 1"], _maps.Warnings());
    }

    [Fact]
    public async Task Too_few_and_too_many_places_are_a_mistake_of_the_caller_and_no_question()
    {
        GeoPoint[] Many(int count) => [.. Enumerable.Repeat(University, count)];

        foreach (var wrong in (Func<Task>[])[() => FindAsync(Many(1)), () => FindAsync(Many(6)), () => FindTimesAsync([], Garage), () => FindTimesAsync(Many(101), Garage)])
        {
            var mistake = await Assert.ThrowsAsync<ArgumentException>(wrong);
            Assert.DoesNotContain("33.5", mistake.ToString(), StringComparison.Ordinal);
        }

        Assert.Empty(_maps.Routes.Questions);
        Assert.Empty(_maps.Warnings());
    }

    private Task<RouteAnswer> FindAsync(params GeoPoint[] places) =>
        _host.Services.GetRequiredService<IRoutes>().FindRouteAsync(places, TestContext.Current.CancellationToken);

    private Task<TravelTimes> FindTimesAsync(IReadOnlyList<GeoPoint> departures, GeoPoint arrival) =>
        _host.Services.GetRequiredService<IRoutes>().FindTravelTimesAsync(departures, arrival, TestContext.Current.CancellationToken);
}
