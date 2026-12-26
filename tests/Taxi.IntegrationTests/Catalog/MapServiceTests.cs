using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Catalog.Application.Search;
using Taxi.Modules.Catalog.Infrastructure.Maps;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>AC-11-l: the rules of a call to a service of the maps, asked through the routes.</summary>
public sealed class MapServiceTests : IAsyncLifetime
{
    /// <summary>Digits that nothing else has.</summary>
    private static readonly GeoPoint[] Places = [new(33.871236, 36.918452), new(33.548151, 36.313371)];

    private static readonly string[] Planted = ["871236", "918452", "548151", "313371"];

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

    [Theory]
    [InlineData("nobody", "NoConnection -")]
    [InlineData("broken", "NoConnection -")]
    [InlineData("broken in the body", "NoConnection ")]
    [InlineData("status 500", "UnexpectedStatus 500")]
    [InlineData("status 404", "UnexpectedStatus 404")]
    [InlineData("status 204", "UnexpectedStatus 204")]
    [InlineData("another address", "UnexpectedStatus 302")]
    [InlineData("status 400 for a wrong question", "UnreadableAnswer 400")]
    [InlineData("no JSON", "UnreadableAnswer 200")]
    [InlineData("no UTF-8", "UnreadableAnswer 200")]
    [InlineData("nothing", "UnreadableAnswer 200")]
    [InlineData("null", "UnreadableAnswer 200")]
    [InlineData("no code", "UnreadableAnswer 200")]
    [InlineData("no route in it", "UnreadableAnswer 200")]
    [InlineData("a negative distance", "UnreadableAnswer 200")]
    [InlineData("a distance beyond every number", "UnreadableAnswer 200")]
    [InlineData("null for the line", "UnreadableAnswer 200")]
    public async Task Each_failure_is_no_answer_and_one_warning_without_the_question(string what, string expected)
    {
        await using var elsewhere = await PlayedMapService.StartAsync();
        _maps.Routes.Reply = what switch
        {
            "nobody" => _maps.Routes.Reply,
            "broken" => PlayedMapService.Break(),
            "broken in the body" => PlayedMapService.Break("""{"code":"Ok","""),
            "status 500" => PlayedMapService.Recorded("route.json", HttpStatusCode.InternalServerError),
            "status 404" => PlayedMapService.Recorded("route.json", HttpStatusCode.NotFound),
            "status 204" => PlayedMapService.Status(HttpStatusCode.NoContent),
            "another address" => PlayedMapService.Redirect(elsewhere.Address),
            "status 400 for a wrong question" => PlayedMapService.Body(HttpStatusCode.BadRequest, """{"code":"InvalidQuery","message":"33.871236"}"""),
            "no JSON" => PlayedMapService.Body(HttpStatusCode.OK, "<html>33.871236</html>"),
            "no UTF-8" => PlayedMapService.Bytes(HttpStatusCode.OK, [.. """{"code":"Ok"""u8, 0xC3, 0x28, .. "\"}"u8]),
            "nothing" => PlayedMapService.Body(HttpStatusCode.OK, ""),
            "null" => PlayedMapService.Body(HttpStatusCode.OK, "null"),
            "no code" => PlayedMapService.Body(HttpStatusCode.OK, """{"routes":[]}"""),
            "no route in it" => PlayedMapService.Body(HttpStatusCode.OK, """{"code":"Ok","routes":[]}"""),
            "a negative distance" => Way("-1", "\"_c`|_A\""),
            "a distance beyond every number" => Way("1e999", "\"_c`|_A\""),
            "null for the line" => Way("1", "null"),
            _ => throw new ArgumentOutOfRangeException(nameof(what)),
        };
        if (what == "nobody")
        {
            await _maps.Routes.DisposeAsync();
        }

        Assert.Equal(RouteOutcome.NotAvailable, (await AskAsync()).Outcome);

        // A broken connection can also lose the status that went before it.
        var warning = Assert.Single(_maps.Warnings());
        Assert.StartsWith($"Warning Routes {expected}", warning, StringComparison.Ordinal);
        Assert.EndsWith(" 1", warning, StringComparison.Ordinal);
        AssertNothingOfTheQuestion();
        Assert.Empty(elsewhere.Questions);
    }

    [Theory]
    [InlineData("")]
    [InlineData("""{"code":"Ok","routes":[{"distance":1,""")]
    public async Task No_call_waits_longer_than_its_limit(string part)
    {
        _maps.Routes.Reply = PlayedMapService.Silence(part);

        var asking = AskAsync();
        await _maps.Routes.WaitForQuestionAsync();
        _maps.Clock.Advance(MapServices.RoutesPatience - TimeSpan.FromMilliseconds(1));
        Assert.False(asking.IsCompleted);
        _maps.Clock.Advance(TimeSpan.FromMilliseconds(1));

        Assert.Equal(RouteOutcome.NotAvailable, (await asking).Outcome);
        Assert.StartsWith("Warning Routes NoAnswerInTime ", Assert.Single(_maps.Warnings()), StringComparison.Ordinal);
        AssertNothingOfTheQuestion();
    }

    [Fact]
    public async Task A_search_waits_its_own_time_and_not_that_of_a_route()
    {
        _maps.Search.Reply = PlayedMapService.Silence("""{"features":[""");

        var asking = _host.Services.GetRequiredService<IMapSearch>()
            .SearchAsync("ساحة", null, 10, Language.Arabic, TestContext.Current.CancellationToken);
        await _maps.Search.WaitForQuestionAsync();
        _maps.Clock.Advance(TimeSpan.FromSeconds(4) - TimeSpan.FromMilliseconds(1));
        // An answer that does not come has no moment to wait for, so this one is short and real.
        await Task.WhenAny(asking, Task.Delay(200, TestContext.Current.CancellationToken));
        Assert.False(asking.IsCompleted);
        _maps.Clock.Advance(TimeSpan.FromMilliseconds(1));

        Assert.Null(await asking);
        Assert.StartsWith("Warning Search NoAnswerInTime ", Assert.Single(_maps.Warnings()), StringComparison.Ordinal);
    }

    [Fact]
    public void The_limits_are_those_of_the_decisions()
    {
        Assert.Equal((3, 4), (MapServices.RoutesPatience.TotalSeconds, MapServices.SearchPatience.TotalSeconds));
    }

    [Fact]
    public async Task After_five_failures_in_a_row_the_service_has_ten_seconds_of_rest()
    {
        _maps.Routes.Reply = PlayedMapService.Break();
        await FailAsync(4);
        _maps.Routes.Reply = PlayedMapService.Recorded("route.json");
        Assert.Equal(RouteOutcome.Found, (await AskAsync()).Outcome);

        // The answer ended the row, so five more are needed.
        _maps.Routes.Reply = PlayedMapService.Break();
        await FailAsync(5);
        Assert.Equal(10, _maps.Routes.Questions.Count);

        // Now nobody asks, and nothing more is in the log.
        _maps.Routes.Reply = PlayedMapService.Recorded("route.json");
        await FailAsync(20);
        _maps.Clock.Advance(TimeSpan.FromSeconds(10) - TimeSpan.FromMilliseconds(1));
        await FailAsync(1);
        Assert.Equal(10, _maps.Routes.Questions.Count);
        Assert.Equal(9, _maps.Warnings().Count);
        Assert.Equal("Warning Routes NoConnection - 5", _maps.Warnings()[^1]);

        _maps.Clock.Advance(TimeSpan.FromMilliseconds(1));
        Assert.Equal(RouteOutcome.Found, (await AskAsync()).Outcome);
        Assert.Equal(RouteOutcome.Found, (await AskAsync()).Outcome);
        Assert.Equal(12, _maps.Routes.Questions.Count);
    }

    [Fact]
    public async Task After_the_rest_one_call_tries_and_the_others_do_not_wait_for_it()
    {
        _maps.Routes.Reply = PlayedMapService.Break();
        await FailAsync(5);
        for (var arrived = 0; arrived < 5; arrived++)
        {
            await _maps.Routes.WaitForQuestionAsync();
        }

        _maps.Clock.Advance(TimeSpan.FromSeconds(10));
        _maps.Routes.Reply = PlayedMapService.Silence();
        var trying = AskAsync();
        await _maps.Routes.WaitForQuestionAsync();
        await FailAsync(3);
        Assert.Equal(6, _maps.Routes.Questions.Count);

        _maps.Clock.Advance(MapServices.RoutesPatience);
        Assert.Equal(RouteOutcome.NotAvailable, (await trying).Outcome);

        // The try failed, so the next rest begins with its end.
        _maps.Clock.Advance(TimeSpan.FromSeconds(10) - TimeSpan.FromMilliseconds(1));
        await FailAsync(1);
        Assert.Equal(6, _maps.Routes.Questions.Count);
        _maps.Clock.Advance(TimeSpan.FromMilliseconds(1));
        _maps.Routes.Reply = PlayedMapService.Recorded("route.json");
        Assert.Equal(RouteOutcome.Found, (await AskAsync()).Outcome);
    }

    [Fact]
    public async Task A_caller_who_goes_away_is_no_failure_and_leaves_the_try_to_the_next_one()
    {
        _maps.Routes.Reply = PlayedMapService.Break();
        await FailAsync(5);
        _maps.Clock.Advance(TimeSpan.FromSeconds(10));
        _maps.Routes.Reply = PlayedMapService.Silence();
        for (var arrived = 0; arrived < 5; arrived++)
        {
            await _maps.Routes.WaitForQuestionAsync();
        }

        using var caller = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var asking = AskAsync(caller.Token);
        await _maps.Routes.WaitForQuestionAsync();
        await caller.CancelAsync();

        var ending = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => asking);
        Assert.All(Planted, part => Assert.DoesNotContain(part, ending.ToString(), StringComparison.Ordinal));
        Assert.Equal(5, _maps.Warnings().Count);
        _maps.Routes.Reply = PlayedMapService.Recorded("route.json");
        Assert.Equal(RouteOutcome.Found, (await AskAsync()).Outcome);
    }

    [Fact]
    public async Task The_readiness_of_the_server_asks_no_service_of_the_maps()
    {
        using var client = _host.CreateClient();

        await client.AskAsync("/health/live");
        await client.AskAsync("/health/ready");

        Assert.Empty(_maps.Routes.Questions);
        Assert.Empty(_maps.Search.Questions);
    }

    private static Microsoft.AspNetCore.Http.RequestDelegate Way(string distance, string line) => PlayedMapService.Body(
        HttpStatusCode.OK, $$"""{"code":"Ok","routes":[{"distance":{{distance}},"duration":1,"geometry":{{line}}}]}""");

    private Task<RouteAnswer> AskAsync(CancellationToken? cancellationToken = null) => _host.Services.GetRequiredService<IRoutes>()
        .FindRouteAsync(Places, cancellationToken ?? TestContext.Current.CancellationToken);

    private async Task FailAsync(int times)
    {
        for (var time = 0; time < times; time++)
        {
            Assert.Equal(RouteOutcome.NotAvailable, (await AskAsync()).Outcome);
        }
    }

    /// <summary>The output of a test is a log too, so it names the planted part and not the line.</summary>
    private void AssertNothingOfTheQuestion() =>
        Assert.All(Planted, part => Assert.False(_maps.Log.Lines.Any(line => line.Contains(part, StringComparison.Ordinal)), part));
}
