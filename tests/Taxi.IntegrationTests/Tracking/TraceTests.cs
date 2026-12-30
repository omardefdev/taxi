using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Catalog.Infrastructure.Maps;
using Taxi.Modules.Tracking.Application;
using Taxi.Modules.Tracking.Domain;
using Taxi.Shared.Primitives;
using Taxi.Shared.Tracking;

namespace Taxi.IntegrationTests.Tracking;

/// <summary>
/// AC-21-e, AC-21-h, AC-21-i, AC-21-j and AC-21-k: the measured distance, with played roads. A matched way is as long as its
/// straight lines there, and a route one and a half times as long.
/// </summary>
public sealed class TraceTests(TestDatabase database) : IClassFixture<TestDatabase>, IAsyncLifetime
{
    /// <summary>One degree of latitude.</summary>
    private const double MetresOfADegree = 111_195.08;

    /// <summary>180 steps are a hair less than 10 km, because a part of a metre counts as a whole one.</summary>
    private const double MetresOfAStep = 9_999.5 / 180;

    private readonly PlayedRoads _roads = new();
    private readonly Guid _driver = Guid.NewGuid();
    private PlayedMaps _maps = null!;
    private PointHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private static DateTimeOffset Start => PointHost.Start;

    public async ValueTask InitializeAsync()
    {
        _maps = await PlayedMaps.StartAsync();
        _maps.Routes.Reply = _roads.ReplyAsync;
        _host = await PointHost.StartAsync(database, _maps.AddTo);
        // A limit of time waits for the test.
        _host.Clock.MovesPauses = true;
    }

    public async ValueTask DisposeAsync()
    {
        await _host.DisposeAsync();
        await _maps.DisposeAsync();
    }

    /// <summary>AC-21-e: which points are the trace of a ride.</summary>
    [Fact]
    public async Task The_trace_has_the_accepted_points_after_the_start_and_up_to_the_end()
    {
        var (after, until) = (Start.AddSeconds(100), Start.AddSeconds(200));
        await _host.AddAsync(
            At(99, 0), At(100, 1), At(101, 2), At(150, 3), At(200, 4), At(201, 5),
            At(160, 6, PointVerdict.Mock, isMock: true), At(161, 7, PointVerdict.Speed), At(162, 8, PointVerdict.Accuracy), At(163, 9, PointVerdict.Clock),
            PointHost.Ping(Guid.NewGuid(), Start.AddSeconds(150), new(33.9, 36.3)),
            // The moment that counts decides, and the order is the one of the measured times.
            PointHost.Ping(_driver, Start.AddDays(-400), new(33.01, 36.3), countsAt: Start.AddSeconds(180)),
            PointHost.Ping(_driver, Start.AddSeconds(150.5), new(33.11, 36.3), countsAt: Start.AddSeconds(300)),
            PointHost.Ping(_driver, Start.AddSeconds(200.0004), new(33.12, 36.3), countsAt: Start.AddSeconds(200.0004)));

        var trace = await _host.CallAsync<ITraceStore, IReadOnlyList<TracePoint>>(store => store.ReadAsync(_driver, after, until, Cancellation));

        // The last one is less than a millisecond after the end, and a trace knows nothing smaller.
        Assert.Equal([33.01, 33.02, 33.03, 33.04, 33.12], trace.Select(point => point.Place.Lat));
        Assert.Equal(Start.AddSeconds(200), trace[^1].CountsAt);
        Assert.Equal(6, trace[1].AccuracyMetres);
    }

    [Fact]
    public async Task A_matched_way_counts_with_its_confidence()
    {
        await _host.AddAsync(Drive(0, 180));
        _roads.MatchedMetres = 12_000;

        Assert.Equal(
            new()
            {
                TracePoints = 181,
                CleanedPoints = 181,
                IsMatched = true,
                MatchedMetres = 12_000,
                CleanedMetres = 10_000,
                MatchConfidence = 90,
                BridgedGaps = 0,
            },
            await MeasureAsync());
        Assert.Single(_maps.Routes.Questions);
        Assert.Equal(12_000, (await MeasureAsync()).Metres);
    }

    /// <summary>AC-21-h and C-15/AC-2: 9 km matched, and 8 km between the cleaned points.</summary>
    [Theory]
    [InlineData(0.40, 50, 40, false)]
    [InlineData(0.49, 50, 49, false)]
    [InlineData(0.4999, 50, 49, false)]
    [InlineData(0.50, 50, 50, true)]
    [InlineData(0.29, 29, 29, true)]
    [InlineData(0.40, 40, 40, true)]
    [InlineData(0, 0, 0, true)]
    [InlineData(1, 100, 100, true)]
    [InlineData(0.999, 100, 99, false)]
    public async Task The_limit_of_the_confidence_says_which_distance_counts(double says, int limit, int confidence, bool isMatched)
    {
        await _host.AddAsync(Drive(0, 144));
        (_roads.Confidence, _roads.MatchedMetres) = (says, 8_999.2);
        await _host.Host.SetAsync("cfg.fare.match_confidence_min_pct", $"{limit}");

        var distance = await MeasureAsync();

        Assert.Equal((confidence, isMatched, isMatched ? 9_000 : 8_000), (distance.MatchConfidence, distance.IsMatched, distance.Metres));
        Assert.Equal((9_000, 8_000), (distance.MatchedMetres, distance.CleanedMetres));
        await _host.Host.SetAsync("cfg.fare.match_confidence_min_pct", "50");
    }

    [Theory]
    [InlineData("stopped", "NoConnection")]
    [InlineData("nonsense", "UnreadableAnswer")]
    [InlineData("status 500", "UnexpectedStatus")]
    public async Task Without_an_answer_the_cleaned_points_count_and_no_route_is_asked(string what, string failure)
    {
        // With a gap, so that a route would be asked.
        await _host.AddAsync(Drive(0, 60).Concat(Drive(100, 160)).ToArray());
        if (what == "stopped")
        {
            await _maps.Routes.DisposeAsync();
        }

        _maps.Routes.Reply = what == "nonsense" ? PlayedMapService.Body(HttpStatusCode.OK, "{}") : PlayedMapService.Status(HttpStatusCode.InternalServerError);

        var distance = await MeasureAsync();

        Assert.Equal((false, 8_889, null, null, 1), (distance.IsMatched, distance.Metres, distance.MatchedMetres, distance.MatchConfidence, distance.BridgedGaps));
        Assert.StartsWith($"Warning Routes {failure}", Assert.Single(_maps.Warnings()), StringComparison.Ordinal);
        Assert.InRange(_maps.Routes.Questions.Count, 0, 2);
        AssertNoPlace();
    }

    [Fact]
    public async Task A_service_that_hangs_ends_with_the_time_of_the_measurement_and_during_its_pause_nobody_asks()
    {
        await _host.AddAsync(Drive(0, 180));
        _maps.Routes.Reply = PlayedMapService.Silence();
        for (var time = 1; time <= 5; time++)
        {
            var measuring = MeasureAsync();
            await _maps.Routes.WaitForQuestionAsync();
            _host.Clock.Advance(TraceMeasurement.Patience - TimeSpan.FromMilliseconds(1));
            Assert.False(measuring.IsCompleted);
            _host.Clock.Advance(TimeSpan.FromMilliseconds(1));

            Assert.Equal((false, 10_000), ((await measuring).IsMatched, (await measuring).Metres));
            Assert.Equal($"Warning Routes NoAnswerInTime - {time}", _maps.Warnings()[^1]);
        }

        Assert.Equal((false, 10_000), ((await MeasureAsync()).IsMatched, (await MeasureAsync()).Metres));
        Assert.Equal((5, 5), (_maps.Routes.Questions.Count, _maps.Warnings().Count));
        AssertNoPlace();
    }

    /// <summary>The match came at once, and the routes for the gaps do not come at all.</summary>
    [Fact]
    public async Task Routes_that_come_late_leave_the_straight_lines_and_count_no_failure()
    {
        await _host.AddAsync(Drive(0, 60).Concat(Drive(100, 160)).ToArray());
        _roads.RouteReply = PlayedMapService.Silence();

        var measuring = MeasureAsync();
        await _maps.Routes.WaitForQuestionAsync();
        await _maps.Routes.WaitForQuestionAsync();
        await _maps.Routes.WaitForQuestionAsync();
        _host.Clock.Advance(TraceMeasurement.Patience);

        Assert.Equal((true, 8_889, 1), ((await measuring).IsMatched, (await measuring).Metres, (await measuring).BridgedGaps));
        Assert.Empty(_maps.Warnings());
        Assert.Equal(TraceMeasurement.Patience, MapServices.RoutesPatience);
    }

    /// <summary>AC-21-j: 5 minutes without a point, in both methods. The gap is 2,222 metres long.</summary>
    [Theory]
    [InlineData(0.9, true)]
    [InlineData(0.1, false)]
    public async Task A_pause_is_bridged_by_the_way_on_the_roads(double confidence, bool isMatched)
    {
        await _host.AddAsync(Drive(0, 60).Concat(Drive(100, 160)).ToArray());
        _roads.Confidence = confidence;

        var distance = await MeasureAsync();

        // Of 160 steps of 55.6 metres 40 are in the gap, and these count one and a half times.
        Assert.Equal((isMatched, 1), (distance.IsMatched, distance.BridgedGaps));
        Assert.InRange(distance.Metres, 9_999, 10_002);
        Assert.InRange(Math.Abs(distance.MatchedMetres!.Value - distance.CleanedMetres), 0, 1);
        Assert.Single(_maps.Routes.Questions, question => question.StartsWith("/route/", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_vehicle_that_stands_for_five_minutes_is_no_gap()
    {
        await _host.AddAsync([.. Drive(0, 60), .. Enumerable.Range(61, 60).Select(step => Step(step, 60)), .. Enumerable.Range(121, 60).Select(step => Step(step, step - 60))]);

        var distance = await MeasureAsync();

        Assert.Equal((181, 121, 0, 6_667), (distance.TracePoints, distance.CleanedPoints, distance.BridgedGaps, distance.CleanedMetres));
        Assert.Single(_maps.Routes.Questions);
    }

    /// <summary>What the service leaves out: a place in the middle of a piece, one between two pieces, and one at each end.</summary>
    [Fact]
    public async Task What_the_match_leaves_out_is_bridged_in_the_same_way()
    {
        await _host.AddAsync(Drive(0, 100));
        _roads.LeavesOut = place => StepOf(place) is 20;
        Assert.Equal((5_556, 0), Of(await MeasureAsync()));

        // Between the places 49 and 50 stands no way.
        (_roads.LeavesOut, _roads.BreaksAt) = (_ => false, place => StepOf(place) == 50);
        Assert.Equal((5_584, 1), Of(await MeasureAsync()));
        Assert.Equal([49, 50], PlayedRoads.PlacesOf(_maps.Routes.Questions[^1]).Select(StepOf));

        // Six steps are bridged now, with 28 metres more for each: from 47 to 50, from 0 to 2 and from 99 to 100.
        _roads.LeavesOut = place => StepOf(place) is 0 or 1 or 48 or 49 or 100;
        var (metres, gaps) = Of(await MeasureAsync());
        Assert.Equal(3, gaps);
        Assert.InRange(metres, 5_722, 5_726);

        static (int Metres, int Gaps) Of(MeasuredDistance distance) => (distance.MatchedMetres!.Value, distance.BridgedGaps);
    }

    /// <summary>AC-21-j: of six gaps the five longest get a route.</summary>
    [Fact]
    public async Task Of_six_gaps_five_get_a_route()
    {
        // The gaps have 13, 14 and so on up to 18 steps, and three places lie between two of them.
        int[] begins = [0, 15, 31, 48, 66, 85, 105];
        await _host.AddAsync([.. begins.SelectMany(first => Drive(first, first + 2))]);

        var distance = await MeasureAsync();

        // 107 steps, of which 80 count one and a half times. The gap of 13 steps does not.
        Assert.Equal((6, 21), (distance.BridgedGaps, distance.CleanedPoints));
        Assert.InRange(distance.Metres - ((107 + (80 / 2)) * MetresOfAStep), 0, 6);
        var routes = _maps.Routes.Questions.Where(question => question.StartsWith("/route/", StringComparison.Ordinal)).ToList();
        Assert.Equal(5, routes.Count);
        Assert.DoesNotContain(routes, question => StepOf(PlayedRoads.PlacesOf(question)[0]) == 2);
    }

    [Fact]
    public async Task Points_that_all_stand_alone_are_not_matched_and_their_gaps_get_routes()
    {
        await _host.AddAsync(Step(0, 0), Step(20, 20), Step(40, 40));

        var distance = await MeasureAsync();

        Assert.Equal((false, null, 2, 3_334), (distance.IsMatched, distance.MatchConfidence, distance.BridgedGaps, distance.Metres));
        Assert.All(_maps.Routes.Questions, question => Assert.StartsWith("/route/", question, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Places_without_a_road_count_from_place_to_place()
    {
        await _host.AddAsync(Drive(0, 180));
        _maps.Routes.Reply = PlayedMapService.Recorded("no-match.json", HttpStatusCode.BadRequest);

        Assert.Equal((false, 10_000, null, null), (await MeasureAsync()) is var distance
            ? (distance.IsMatched, distance.Metres, distance.MatchedMetres, distance.MatchConfidence) : default);
        Assert.Empty(_maps.Warnings());
    }

    /// <summary>AC-21-k.</summary>
    [Fact]
    public async Task No_point_and_points_on_one_spot_ask_the_route_service_nothing()
    {
        Assert.Equal(new() { TracePoints = 0, CleanedPoints = 0, IsMatched = false, CleanedMetres = 0, BridgedGaps = 0 }, await MeasureAsync());

        await _host.AddAsync([.. Enumerable.Range(0, 100).Select(step => Step(step, 7))]);
        Assert.Equal(new() { TracePoints = 100, CleanedPoints = 1, IsMatched = false, CleanedMetres = 0, BridgedGaps = 0 }, await MeasureAsync());
        Assert.Empty(_maps.Routes.Questions);
    }

    /// <summary>A place 30 km away, which the check of its arrival let through, is no part of either distance.</summary>
    [Fact]
    public async Task A_false_place_goes_before_the_match_is_asked()
    {
        await _host.AddAsync([.. Drive(0, 180), PointHost.Ping(_driver, Start.AddSeconds(452), new(33.8, 36.3))]);

        var distance = await MeasureAsync();

        Assert.Equal((182, 181, 10_000), (distance.TracePoints, distance.CleanedPoints, distance.Metres));
        Assert.DoesNotContain("33.8", Assert.Single(_maps.Routes.Questions), StringComparison.Ordinal);
    }

    /// <summary>A point of the trace of one test, by its second and a place of its own.</summary>
    private LocationPing At(int second, int place, PointVerdict verdict = PointVerdict.Accepted, bool isMock = false) =>
        PointHost.Ping(_driver, Start.AddSeconds(second), new(33 + (place / 100.0), 36.3), verdict, isMock);

    /// <summary>A drive to the north at 40 km/h: a point every five seconds and every 55.6 metres.</summary>
    private LocationPing[] Drive(int first, int last) => [.. Enumerable.Range(first, last - first + 1).Select(step => Step(step, step))];

    private LocationPing Step(int time, int place) =>
        PointHost.Ping(_driver, Start.AddSeconds(5 * time), new(33.5 + (place * MetresOfAStep / MetresOfADegree), 36.3));

    private static int StepOf(GeoPoint place) => (int)Math.Round((place.Lat - 33.5) * MetresOfADegree / MetresOfAStep);

    private Task<MeasuredDistance> MeasureAsync() => _host.CallAsync<IDriverTraces, MeasuredDistance>(
        traces => traces.MeasureAsync(_driver, Start.AddSeconds(-1), Start.AddHours(1), Cancellation));

    /// <summary>Every latitude of a test begins so, and nothing else in the log does.</summary>
    private void AssertNoPlace() => Assert.DoesNotContain(_maps.Log.Lines, line => line.Contains("33.5", StringComparison.Ordinal));
}
