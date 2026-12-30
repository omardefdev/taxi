using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Catalog.Infrastructure.Maps;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>AC-21-g and AC-21-i: the match of a trace that another module gets.</summary>
public sealed class MatchTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Start = new(2027, 3, 1, 20, 59, 30, 654, TimeSpan.Zero);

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
    public async Task A_trace_in_one_piece_has_its_metres_and_its_confidence()
    {
        _maps.Routes.Reply = PlayedMapService.Recorded("match.json");

        var answer = await MatchAsync(Trace(8));

        Assert.Equal(MatchOutcome.Matched, answer.Outcome);
        Assert.Equal([new(0, 7, 201.3, 0.8901806299)], answer.Pieces);
        // The same text under every culture, whole seconds, and a radius between 5 and 30 metres.
        Assert.Equal(
            [
                "/match/v1/driving/36.300000,33.500000;36.300000,33.500500;36.300000,33.501000;36.300000,33.501500;"
                + "36.300000,33.502000;36.300000,33.502500;36.300000,33.503000;36.300000,33.503500"
                + "?timestamps=1803934770;1803934775;1803934780;1803934785;1803934790;1803934795;1803934800;1803934805"
                + "&radiuses=5;8;13;18;23;28;30;30&gaps=ignore&overview=false&generate_hints=false",
            ],
            _maps.Routes.Questions);
    }

    [Fact]
    public async Task What_the_service_leaves_out_is_in_no_piece()
    {
        _maps.Routes.Reply = PlayedMapService.Recorded("match-in-pieces.json");
        Assert.Equal([new(0, 3, 92.6, 0.7037772529), new(4, 7, 185.9, 0.9784892663)], (await MatchAsync(Trace(8))).Pieces);

        // A place in the middle of a piece: the way goes on without it.
        _maps.Routes.Reply = PlayedMapService.Recorded("match-without-a-place.json");
        Assert.Equal([new(0, 8, 226.7, 0.08860859454)], (await MatchAsync(Trace(9))).Pieces);

        _maps.Routes.Reply = PlayedMapService.Recorded("match-without-the-first.json");
        Assert.Equal([new(1, 6, 136.1, 0.9684879357)], (await MatchAsync(Trace(7))).Pieces);
        Assert.Empty(_maps.Warnings());
    }

    [Theory]
    [InlineData("no-match.json")]
    [InlineData("no-segment.json")]
    public async Task Places_that_fit_to_no_road_have_no_road(string file)
    {
        _maps.Routes.Reply = PlayedMapService.Recorded(file, HttpStatusCode.BadRequest);

        var answer = await MatchAsync(Trace(4));

        Assert.Equal((MatchOutcome.NoRoad, 0), (answer.Outcome, answer.Pieces.Count));
        Assert.Empty(_maps.Warnings());
    }

    [Theory]
    [InlineData("too big", "UnreadableAnswer 400")]
    [InlineData("another code", "UnreadableAnswer 400")]
    [InlineData("status 500", "UnexpectedStatus 500")]
    [InlineData("no JSON", "UnreadableAnswer 200")]
    [InlineData("""{"code":"Ok"}""", "UnreadableAnswer 200")]
    [InlineData("""{"code":"Ok","matchings":[],"tracepoints":[null,null]}""", "UnreadableAnswer 200")]
    [InlineData("""{"code":"Ok","matchings":[{"distance":1,"confidence":1}],"tracepoints":[{"matchings_index":0}]}""", "UnreadableAnswer 200")]
    [InlineData("""{"code":"Ok","matchings":[{"distance":1,"confidence":1}],"tracepoints":[null,null]}""", "UnreadableAnswer 200")]
    [InlineData("""{"code":"Ok","matchings":[{"distance":1,"confidence":1}],"tracepoints":[{"matchings_index":0},{"matchings_index":1}]}""", "UnreadableAnswer 200")]
    [InlineData("""{"code":"Ok","matchings":[{"distance":1,"confidence":1}],"tracepoints":[{"matchings_index":-1},{"matchings_index":0}]}""", "UnreadableAnswer 200")]
    [InlineData("""{"code":"Ok","matchings":[{"distance":1,"confidence":1}],"tracepoints":[{},{"matchings_index":0}]}""", "UnreadableAnswer 200")]
    [InlineData("""{"code":"Ok","matchings":[{"distance":1,"confidence":1},{"distance":1,"confidence":1}],"tracepoints":[{"matchings_index":1},{"matchings_index":0}]}""", "UnreadableAnswer 200")]
    [InlineData("""{"code":"Ok","matchings":[{"distance":-1,"confidence":1}],"tracepoints":[{"matchings_index":0},{"matchings_index":0}]}""", "UnreadableAnswer 200")]
    [InlineData("""{"code":"Ok","matchings":[{"distance":1,"confidence":1.1}],"tracepoints":[{"matchings_index":0},{"matchings_index":0}]}""", "UnreadableAnswer 200")]
    [InlineData("""{"code":"Ok","matchings":[{"distance":1}],"tracepoints":[{"matchings_index":0},{"matchings_index":0}]}""", "UnreadableAnswer 200")]
    public async Task Each_failure_is_not_available_and_one_warning_without_the_question(string what, string expected)
    {
        _maps.Routes.Reply = what switch
        {
            "too big" => PlayedMapService.Recorded("match-too-big.json", HttpStatusCode.BadRequest),
            "another code" => PlayedMapService.Body(HttpStatusCode.BadRequest, """{"code":"InvalidValue","message":"33.871236"}"""),
            "status 500" => PlayedMapService.Recorded("match.json", HttpStatusCode.InternalServerError),
            "no JSON" => PlayedMapService.Body(HttpStatusCode.OK, "<html>33.871236</html>"),
            _ => PlayedMapService.Body(HttpStatusCode.OK, what),
        };

        var answer = await MatchAsync([Place(new(33.871236, 36.918452), 0), Place(new(33.548151, 36.313371), 900)]);

        Assert.Equal((MatchOutcome.NotAvailable, 0), (answer.Outcome, answer.Pieces.Count));
        Assert.Equal([$"Warning Routes {expected} 1"], _maps.Warnings());
        AssertNoPlanted();
    }

    [Fact]
    public async Task A_service_that_hangs_costs_the_time_of_one_question_and_one_failure_for_all_parts()
    {
        _maps.Routes.Reply = PlayedMapService.Silence();
        var asking = MatchAsync(Trace(2000));
        for (var part = 0; part < 5; part++)
        {
            await _maps.Routes.WaitForQuestionAsync();
        }

        _maps.Clock.Advance(MapServices.RoutesPatience - TimeSpan.FromMilliseconds(1));
        Assert.False(asking.IsCompleted);
        _maps.Clock.Advance(TimeSpan.FromMilliseconds(1));

        Assert.Equal(MatchOutcome.NotAvailable, (await asking).Outcome);
        Assert.Equal(["Warning Routes NoAnswerInTime - 1"], _maps.Warnings());
    }

    [Fact]
    public async Task After_five_failures_no_match_is_asked_either_and_a_route_neither()
    {
        _maps.Routes.Reply = PlayedMapService.Break();
        for (var time = 0; time < 5; time++)
        {
            Assert.Equal(MatchOutcome.NotAvailable, (await MatchAsync(Trace(3))).Outcome);
        }

        var asked = _maps.Routes.Questions.Count;
        Assert.Equal(MatchOutcome.NotAvailable, (await MatchAsync(Trace(2000))).Outcome);
        Assert.Equal(RouteOutcome.NotAvailable, (await Routes.FindRouteAsync([new(33.5, 36.3), new(33.6, 36.3)], TestContext.Current.CancellationToken)).Outcome);
        Assert.Equal((asked, 5), (_maps.Routes.Questions.Count, _maps.Warnings().Count));

        _maps.Clock.Advance(TimeSpan.FromSeconds(10));
        _maps.Routes.Reply = PlayedMapService.Recorded("match.json");
        Assert.Equal(MatchOutcome.Matched, (await MatchAsync(Trace(8))).Outcome);
    }

    /// <summary>AC-21-g: 2,000 places go in even parts that share their borders, and no metre is lost or counted twice.</summary>
    [Fact]
    public async Task A_long_trace_goes_in_parts_whose_metres_add_up()
    {
        _maps.Routes.Reply = new PlayedRoads().ReplyAsync;
        var trace = Trace(2000);

        var answer = await MatchAsync(trace);

        Assert.Equal([400, 401, 401, 401, 401], _maps.Routes.Questions.Select(question => PlayedRoads.PlacesOf(question).Count).Order());
        Assert.Equal((5, 0, 1999), (answer.Pieces.Count, answer.Pieces[0].First, answer.Pieces[^1].Last));
        Assert.All(answer.Pieces.Zip(answer.Pieces.Skip(1)), pair => Assert.Equal(pair.First.Last, pair.Second.First));
        Assert.Equal(PlayedRoads.LengthOf([.. trace.Select(place => place.Place)]), answer.Pieces.Sum(piece => piece.Metres), 0.5);
    }

    [Theory]
    [InlineData(500, 1)]
    [InlineData(501, 2)]
    [InlineData(999, 2)]
    [InlineData(1000, 3)]
    [InlineData(20000, 41)]
    public async Task No_question_has_more_places_than_the_service_takes(int places, int parts)
    {
        _maps.Routes.Reply = new PlayedRoads().ReplyAsync;

        Assert.Equal(parts, (await MatchAsync(Trace(places))).Pieces.Count);

        Assert.All(_maps.Routes.Questions, question => Assert.InRange(PlayedRoads.PlacesOf(question).Count, 2, RouteService.MostMatchedPlaces));
        Assert.Contains(
            $"\"--max-matching-size\", \"{RouteService.MostMatchedPlaces}\"", Repository.Read("deploy/compose.yaml"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task No_match_goes_through_a_gap_and_a_place_alone_is_a_piece_without_a_question()
    {
        _maps.Routes.Reply = new PlayedRoads { Confidence = 0.4 }.ReplyAsync;
        var trace = Trace(6, gapsBefore: [2, 3]);

        var answer = await MatchAsync(trace);

        Assert.Equal([(0, 1, 0.4), (2, 2, 1), (3, 5, 0.4)], answer.Pieces.Select(piece => (piece.First, piece.Last, piece.Confidence)));
        Assert.Equal(0, answer.Pieces[1].Metres);
        Assert.Equal([2, 3], _maps.Routes.Questions.Select(question => PlayedRoads.PlacesOf(question).Count).Order());

        // Nothing but places that stand alone.
        Assert.Equal(3, (await MatchAsync(Trace(3, gapsBefore: [1, 2]))).Pieces.Count);
        Assert.Equal(2, _maps.Routes.Questions.Count);
    }

    [Fact]
    public async Task One_part_without_a_road_is_no_road_for_the_whole()
    {
        var roads = new PlayedRoads();
        _maps.Routes.Reply = context => PlayedRoads.PlacesOf(context.Request.Path).Count == 2
            ? PlayedMapService.Recorded("no-match.json", HttpStatusCode.BadRequest)(context)
            : roads.ReplyAsync(context);

        Assert.Equal(MatchOutcome.NoRoad, (await MatchAsync(Trace(6, gapsBefore: [2]))).Outcome);
        Assert.Empty(_maps.Warnings());
    }

    [Fact]
    public async Task A_caller_who_goes_away_is_no_failure_and_fewer_than_two_places_are_a_mistake()
    {
        _maps.Routes.Reply = PlayedMapService.Silence();
        using var caller = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var asking = Routes.MatchAsync(Trace(3), caller.Token);
        await _maps.Routes.WaitForQuestionAsync();
        await caller.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => asking);

        var mistake = await Assert.ThrowsAsync<ArgumentException>(() => MatchAsync([Place(new(33.871236, 36.918452), 0)]));
        Assert.DoesNotContain("871236", mistake.ToString(), StringComparison.Ordinal);
        Assert.Empty(_maps.Warnings());
    }

    /// <summary>Places that are 55 metres and five seconds apart, each one less accurate than the one before it.</summary>
    private static List<TracePlace> Trace(int count, params int[] gapsBefore) =>
        [.. Enumerable.Range(0, count).Select(index => new TracePlace
        {
            Place = new(Math.Round(33.5 + (index * 0.0005), 6), 36.3),
            Moment = Start.AddSeconds(5 * index),
            AccuracyMetres = 3 + (5 * index),
            AfterGap = gapsBefore.Contains(index),
        })];

    private static TracePlace Place(GeoPoint place, int second) => new() { Place = place, Moment = Start.AddSeconds(second), AccuracyMetres = 6 };

    private IRoutes Routes => _host.Services.GetRequiredService<IRoutes>();

    private Task<MatchAnswer> MatchAsync(IReadOnlyList<TracePlace> trace) => Routes.MatchAsync(trace, TestContext.Current.CancellationToken);

    /// <summary>The output of a test is a log too, so it names the planted part and not the line.</summary>
    private void AssertNoPlanted() => Assert.All(
        ["871236", "918452", "548151", "313371"],
        part => Assert.False(_maps.Log.Lines.Any(line => line.Contains(part, StringComparison.Ordinal)), part));
}
