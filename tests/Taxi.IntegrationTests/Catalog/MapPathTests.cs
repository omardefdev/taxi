using System.Globalization;
using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Admin.Application;
using Taxi.Shared.Maps;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>AC-11-q, AC-11-r and AC-11-s: the three paths of the apps, with played services.</summary>
public sealed class MapPathTests(IdentityServer server) : IClassFixture<IdentityServer>, IAsyncLifetime
{
    private const string Route = "/maps/route?fromLat=33.51081&fromLng=36.28374&toLat=33.52983&toLng=36.32512";

    /// <summary>Digits and letters that nothing else has. A log could round a number, so the first digits are enough.</summary>
    private static readonly string[] Planted = ["33.5174", "36.2913", "91.8712", "33.9174", "517483", "291357", "zmrdh", "qasr", "زمردة", "%D8%B2%D9%85%D8%B1"];

    private PlayedMaps _maps = null!;
    private TaxiHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _maps = await PlayedMaps.StartAsync();
        _host = server.Start(_maps.AddTo);
    }

    public async ValueTask DisposeAsync()
    {
        await _host.DisposeAsync();
        await _maps.DisposeAsync();
    }

    [Fact]
    public async Task The_three_paths_answer_a_rider_and_a_driver()
    {
        _maps.Search.Reply = PlayedMapService.Recorded("search.json");
        _maps.Routes.Reply = PlayedMapService.Recorded("route.json");
        var rider = await RiderAsync();
        var driver = await DriverAsync();

        foreach (var user in (AppUser[])[rider, driver])
        {
            var found = await user.AskAsync("/maps/search?q=" + Uri.EscapeDataString("ساحة الأمويين") + "&lat=33.513807&lng=36.276528");
            Assert.StartsWith(
                """{"items":[{"name":"ساحة الأمويين","description":"حي أبو رمانة، بلدية المهاجرين، محافظة دمشق","place":{"lat":33.513796,"lng":36.27658}},{""",
                found.Text,
                StringComparison.Ordinal);
            Assert.EndsWith("""],"complete":true}""", found.Text, StringComparison.Ordinal);

            var route = await user.AskAsync(Route);
            Assert.StartsWith("""{"distanceMetres":6736,"durationSeconds":532,"line":""", route.Text, StringComparison.Ordinal);
            Assert.InRange(RouteLine.Read(route.Member("line")!)[0].MetresTo(new(33.51081, 36.28374)), 0, 100);
        }

        _maps.Search.Reply = PlayedMapService.Recorded("reverse-of-a-house.json");
        rider.Language = "en";
        Assert.Equal(
            """{"name":"شارع حسن سمرة 232","description":"حي كفر سوسة البلد, بلدية كفر سوسة, محافظة دمشق","complete":true}""",
            (await rider.AskAsync("/maps/reverse?lat=33.5022&lng=36.27625")).Text);
        _maps.Search.Reply = PlayedMapService.Recorded("reverse-in-the-desert.json");
        Assert.Equal("""{"complete":true}""", (await driver.AskAsync("/maps/reverse?lat=34.2&lng=38.9")).Text);
        Assert.Equal(["ar", "ar", "en", "ar"], _maps.Search.Questions.Select(question => question.Split("lang=")[1][..2]));
        Assert.Equal(
            "/route/v1/driving/36.283740,33.510810;36.325120,33.529830", _maps.Routes.Questions[0].Split('?')[0]);
    }

    [Fact]
    public async Task A_place_of_the_table_is_found_by_the_app()
    {
        _maps.Search.Reply = PlayedMapService.Recorded("search-of-nothing.json");
        await using var scope = _host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IPlaces>().AddAsync(
            Actor.System, new() { NameArabic = "مكتب الشركة", NameEnglish = "Company office", Point = new(33.6, 36.4) }, Cancellation);
        var rider = await RiderAsync();
        rider.Language = "en";

        Assert.Equal(
            """{"items":[{"name":"Company office","place":{"lat":33.6,"lng":36.4}}],"complete":true}""",
            (await rider.AskAsync("/maps/search?q=" + Uri.EscapeDataString("مكتب"))).Text);
        Assert.Equal("""{"name":"Company office","complete":true}""", (await rider.AskAsync("/maps/reverse?lat=33.6001&lng=36.4")).Text);
    }

    [Fact]
    public async Task Nobody_without_a_session_gets_an_answer()
    {
        var stranger = server.Rider();
        stranger.Host = _host;

        foreach (var path in (string[])["/maps/search?q=ab", "/maps/reverse?lat=33.5&lng=36.3", Route, "/maps/route"])
        {
            Assert.Equal("401 identity.session_expired", await stranger.TryAsync(path));
        }

        Assert.Empty(_maps.Search.Questions);
        Assert.Empty(_maps.Routes.Questions);
    }

    [Fact]
    public async Task A_missing_or_wrong_value_is_refused_and_named_when_it_is_a_number_outside_the_earth()
    {
        var rider = await RiderAsync();
        var wrong = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["/maps/search"] = "",
            ["/maps/search?q=ab&lat=x&lng=36"] = "",
            ["/maps/search?q=ab&lat=33.5"] = "lng required",
            ["/maps/search?q=ab&lng=36.3"] = "lat required",
            ["/maps/search?q=ab&lat=90.1&lng=-180.1"] = "lat out_of_range, lng out_of_range",
            ["/maps/search?q=ab&lat=NaN&lng=36.3"] = "lat out_of_range",
            ["/maps/search?q=" + new string('a', 101)] = "q out_of_range",
            ["/maps/reverse"] = "",
            ["/maps/reverse?lat=33.5"] = "",
            ["/maps/reverse?lat=&lng=36.3"] = "",
            // A comma separates thousands here, so this is 335 degrees.
            ["/maps/reverse?lat=33,5&lng=36.3"] = "lat out_of_range",
            ["/maps/reverse?lat=33.5&lng=Infinity"] = "lng out_of_range",
            ["/maps/route?fromLat=33.5&fromLng=36.3&toLat=33.6"] = "",
            ["/maps/route?fromLat=33.5&fromLng=36.3&toLat=91&toLng=181"] = "toLat out_of_range, toLng out_of_range",
            ["/maps/route?fromLat=-91&fromLng=-181&toLat=33&toLng=36"] = "fromLat out_of_range, fromLng out_of_range",
        };

        foreach (var (path, fields) in wrong)
        {
            var answer = await rider.AskAsync(path);

            Assert.True(AppUser.Short(answer) == "400 common.validation_failed", path);
            Assert.Equal((path, fields), (path, Fields(answer)));
        }

        Assert.Empty(_maps.Search.Questions);
        Assert.Empty(_maps.Routes.Questions);
    }

    [Fact]
    public async Task A_failure_of_a_service_has_its_code_or_an_answer_that_is_not_complete()
    {
        _maps.Search.Reply = PlayedMapService.Status(HttpStatusCode.InternalServerError);
        var driver = await DriverAsync();

        _maps.Routes.Reply = PlayedMapService.Recorded("no-segment.json", HttpStatusCode.BadRequest);
        Assert.Equal("422 catalog.route_not_found", await driver.TryAsync(Route));
        _maps.Routes.Reply = PlayedMapService.Recorded("no-route.json", HttpStatusCode.BadRequest);
        Assert.Equal("422 catalog.route_not_found", await driver.TryAsync(Route));
        _maps.Routes.Reply = PlayedMapService.Break();
        Assert.Equal("503 common.temporarily_unavailable", await driver.TryAsync(Route));

        Assert.Equal("""{"items":[],"complete":false}""", (await driver.AskAsync("/maps/search?q=ab")).Text);
        Assert.Equal("""{"complete":false}""", (await driver.AskAsync("/maps/reverse?lat=34.2&lng=38.9")).Text);
    }

    [Fact]
    public async Task The_settings_of_the_search_have_limits_and_work_at_once()
    {
        _maps.Search.Reply = PlayedMapService.Recorded("search.json");
        var rider = await RiderAsync();
        foreach (var (key, value) in (IEnumerable<(string, string)>)[
            ("cfg.maps.search_min_chars", "0"), ("cfg.maps.search_min_chars", "6"),
            ("cfg.maps.search_results", "2"), ("cfg.maps.search_results", "21")])
        {
            await Assert.ThrowsAsync<Taxi.Shared.Errors.AppException>(() => ChangeAsync(key, value));
        }

        await ChangeAsync("cfg.maps.search_results", "3");
        await ChangeAsync("cfg.maps.search_min_chars", "5");

        Assert.Equal("""{"items":[],"complete":true}""", (await rider.AskAsync("/maps/search?q=" + Uri.EscapeDataString("ساحة"))).Text);
        Assert.Empty(_maps.Search.Questions);
        await rider.AskAsync("/maps/search?q=" + Uri.EscapeDataString("ساحة ا"));
        Assert.Contains("&limit=3&", Assert.Single(_maps.Search.Questions), StringComparison.Ordinal);

        // Back to the defaults, because the class shares its database.
        await ChangeAsync("cfg.maps.search_results", "10", rowVersion: 1);
        await ChangeAsync("cfg.maps.search_min_chars", "2", rowVersion: 1);
    }

    [Fact]
    public async Task After_every_kind_of_request_no_place_and_no_text_is_in_the_log()
    {
        _host.UseKestrel(0);
        var rider = await RiderAsync();
        var right = $"/maps/search?q={Uri.EscapeDataString("zmrdh qasr زمردة")}&lat=33.517483&lng=36.291357";
        string[] paths =
        [
            right,
            "/maps/reverse?lat=33.517483&lng=36.291357",
            "/maps/route?fromLat=33.517483&fromLng=36.291357&toLat=33.917483&toLng=36.291357",
        ];
        string[] wrong =
        [
            right.Replace("lat=33.517483", "lat=91.871236", StringComparison.Ordinal),
            right + "zmrdh",
            $"/maps/search?q={string.Concat(Enumerable.Repeat("zmrdh", 30))}",
            "/maps/reverse?lat=33.517483&lng=zmrdh",
            "/maps/reverse?lat=91.871236&lng=36.291357",
            "/maps/route?fromLat=33.517483&fromLng=36.291357&toLat=33.917483",
        ];
        var asked = 0;

        foreach (var reply in (Microsoft.AspNetCore.Http.RequestDelegate[])
        [
            PlayedMapService.Recorded("search.json"),
            PlayedMapService.Recorded("route.json"),
            PlayedMapService.Recorded("no-segment.json", HttpStatusCode.BadRequest),
            PlayedMapService.Body(HttpStatusCode.BadRequest, "zmrdh qasr 33.517483,36.291357"),
            PlayedMapService.Body(HttpStatusCode.OK, """{"features":"zmrdh 33.517483"}"""),
            PlayedMapService.Break(),
        ])
        {
            _maps.Search.Reply = _maps.Routes.Reply = reply;
            foreach (var path in paths)
            {
                await rider.AskAsync(path);
                asked++;
            }
        }

        foreach (var path in wrong)
        {
            Assert.Equal("400 common.validation_failed", await rider.TryAsync(path));
            asked++;
        }

        var stranger = server.Rider();
        stranger.Host = _host;
        foreach (var path in paths)
        {
            Assert.Equal("401 identity.session_expired", await stranger.TryAsync(path));
            asked++;
        }

        var lines = _maps.Log.Lines;
        Assert.Equal(asked, lines.Count(line => line.Contains("RequestLogMiddleware", StringComparison.Ordinal)
            && line.Contains("GET /api/v1/maps/", StringComparison.Ordinal)));
        Assert.Contains(lines, line => line.Contains("The map service", StringComparison.Ordinal));
        // The output of a test is a log too, so it names the planted part and not the line.
        Assert.All(Planted, part => Assert.False(lines.Any(line => line.Contains(part, StringComparison.OrdinalIgnoreCase)), part));
        // The search sees what is there: both services got the planted values.
        Assert.Contains(_maps.Search.Questions, question => question.Contains("zmrdh", StringComparison.Ordinal) && question.Contains("33.517483", StringComparison.Ordinal));
        Assert.Contains(_maps.Routes.Questions, question => question.Contains("36.291357,33.517483", StringComparison.Ordinal));
    }

    /// <summary>The refused fields of an answer with their codes.</summary>
    internal static string Fields(Answer answer) =>
        answer.Json.TryGetProperty("errors", out var errors)
            ? string.Join(", ", errors.EnumerateObject().Select(field => $"{field.Name} {field.Value[0].GetProperty("code").GetString()}"))
            : "";

    private async Task<AppUser> RiderAsync()
    {
        var rider = server.Rider();
        rider.Host = _host;
        return await rider.EnterAsync();
    }

    private async Task<AppUser> DriverAsync()
    {
        var driver = await server.DriverAsync();
        driver.Host = _host;
        return await driver.EnterAsync();
    }

    private async Task ChangeAsync(string key, string value, int rowVersion = 0)
    {
        await using var scope = _host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SettingService>()
            .ChangeAsync(new(key, "global", value, rowVersion), Cancellation);
    }
}
