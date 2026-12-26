using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Admin.Api.Panel;
using Taxi.Shared.Maps;
using Taxi.Shared.Panel;
using Taxi.Shared.Primitives;

namespace Taxi.IntegrationTests.Panel;

/// <summary>AC-12-p and AC-12-q: the content policies, the map of the panel and its trial page.</summary>
public sealed partial class MapPageTests(PanelServer server) : IClassFixture<PanelServer>, IAsyncLifetime
{
    internal const string PolicyWithoutMap =
        "default-src 'none'; style-src 'self'; form-action 'self'; base-uri 'none'; frame-ancestors 'none'";

    internal const string PolicyWithMap = PolicyWithoutMap + "; script-src 'self'; connect-src " + TaxiHost.MapOfClients + "/; img-src data:";

    private const string Trial = "/admin/map/trial";

    /// <summary>Every test begins without a zone, because a map opens in the middle of the active ones.</summary>
    public async ValueTask InitializeAsync()
    {
        await server.Staff.ExecuteAsync("DELETE FROM catalog.zones");
        // The copy of the middle is old then.
        server.Staff.Clock.Advance(TimeSpan.FromMinutes(1));
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    // The content policy

    [Fact]
    public async Task Every_page_without_a_map_has_the_policy_of_before_and_a_page_with_a_map_the_wider_one()
    {
        await using var host = Development();
        using var browser = await server.BrowserOfAsync(await server.Staff.JoinAsync("SystemAdmin"), host);
        var pages = host.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(page => page.RoutePattern.RawText is { } template && PanelRoutes.Contains("/" + template.Trim('/')))
            .Where(page => page.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.Contains(HttpMethods.Get) != false)
            .ToDictionary(
                page => "/" + page.RoutePattern.RawText!.Trim('/'),
                page => page.Metadata.GetMetadata<ShowsMapAttribute>() is not null);

        Assert.Equal(
            [
                PanelRoutes.File, PanelRoutes.Map, Trial, PanelRoutes.Places, PanelRoutes.Places + "/new", PanelRoutes.Places + "/{id:guid}",
                PanelRoutes.Zones, PanelRoutes.Zones + "/new", PanelRoutes.Zones + "/{id:guid}",
            ],
            pages.Where(page => page.Value).Select(page => page.Key).Order(StringComparer.Ordinal));
        Assert.Contains(PanelRoutes.Home, pages.Keys);
        foreach (var (template, hasMap) in pages)
        {
            // A page of a record is opened with one, because a page of a failure has no map.
            var ofRecord = template.IndexOf("/{id:guid}", StringComparison.Ordinal);
            var address = template == PanelRoutes.File ? PanelFiles.Script
                : ofRecord < 0 ? template.Replace("{token}", "x", StringComparison.Ordinal)
                : template.Replace("{id:guid}", (await RecordOfAsync(template[..ofRecord], template[ofRecord..])).ToString(), StringComparison.Ordinal);
            var answer = await browser.GetAsync(address);
            Assert.True(ofRecord < 0 || answer.Status == 200, address);
            Assert.Equal(
                (address, hasMap ? PolicyWithMap : PolicyWithoutMap),
                (address, Assert.Single(answer.Headers.GetValues("Content-Security-Policy"))));
        }

        // Only a version that is still to start has a page before its withdrawal.
        async Task<Guid> RecordOfAsync(string kind, string page) => page.EndsWith("/withdraw", StringComparison.Ordinal)
            ? await server.Staff.AddPublishedAsync(CatalogCalls.RuleForm(
                await server.AddRecordAsync(PanelRoutes.ServiceTypes), null, DamascusTime.MomentOf(new(2029, 1, 1), TimeOnly.MinValue)))
            : await server.AddRecordAsync(kind);
    }

    [Fact]
    public async Task A_refused_page_with_a_map_has_the_policy_of_before()
    {
        using var stranger = new Browser(server.Host);

        var answer = await stranger.GetAsync(PanelRoutes.Map);

        Assert.Equal((303, "/admin/sign-in"), (answer.Status, answer.Location));
        Assert.Equal(PolicyWithoutMap, Assert.Single(answer.Headers.GetValues("Content-Security-Policy")));
    }

    [Theory]
    [InlineData("", "saved", 200, true)]
    [InlineData("", "400", 400, true)]
    [InlineData("", "409", 409, true)]
    [InlineData("", "404", 404, false)]
    [InlineData("", "redirect", 302, false)]
    [InlineData("", "refused", 409, false)] // the page of a failure
    [InlineData("", "fails", 409, false)] // the page of a failure in the place of the form
    [InlineData("/without", "400", 400, false)]
    public async Task A_form_with_a_map_keeps_its_policy_when_it_comes_back_and_nothing_else_does(string address, string outcome, int status, bool hasMap)
    {
        var (_, browser) = await server.SignInAsync("Accountant");
        using (browser)
        {
            await browser.OpenAsync("/admin");
            var token = browser.Page.Forms[0].Hidden.Single(field => field.Name == "__RequestVerificationToken");

            var answer = await browser.PostAsync(ProbePages.Drawing + address, token, ("outcome", outcome));

            Assert.Equal(
                (status, hasMap ? PolicyWithMap : PolicyWithoutMap),
                (answer.Status, Assert.Single(answer.Headers.GetValues("Content-Security-Policy"))));
            Assert.Equal("no-store", Assert.Single(answer.Headers.GetValues("Cache-Control")));
        }
    }

    [Fact]
    public void No_view_holds_a_script_or_a_style_or_a_handler()
    {
        var views = Directory.GetFiles(Path.Combine(Repository.Root, "src"), "*.cshtml", SearchOption.AllDirectories);

        Assert.Contains(views, view => Path.GetFileName(view) == "_Map.cshtml");
        Assert.All(views, view => Assert.DoesNotMatch(TextOfAScript(), File.ReadAllText(view)));
    }

    [Theory]
    [InlineData("<script>let a;</script>")]
    [InlineData("<script type=\"module\">import 'a';</script>")]
    [InlineData("<script src=\"/admin/a.mjs\"> let a; </script>")]
    [InlineData("<style>p { color: red }</style>")]
    [InlineData("<p style=\"color: red\">")]
    [InlineData("<button onclick=\"a()\">")]
    [InlineData("<a href=\"javascript:a()\">")]
    public void The_look_at_a_view_finds_every_kind_of_script(string view) => Assert.Matches(TextOfAScript(), view);

    // The map

    [Theory]
    [InlineData("ar", "الخريطة", "تكبير", "تعذّر عرض الخريطة.")]
    [InlineData("en", "The map", "Zoom in", "The map cannot be shown.")]
    public async Task Every_staff_member_has_the_map_in_the_language_of_the_page(string language, string title, string nearer, string notShown)
    {
        var (_, browser) = await server.SignInAsync("Auditor");
        using (browser)
        {
            await browser.OpenAsync("/admin");
            var home = await browser.SendAsync("/admin/language", ("language", language));
            Assert.Contains("href=\"/admin/map\"", home.Html, StringComparison.Ordinal);

            var page = await browser.OpenAsync(PanelRoutes.Map);

            Assert.Equal((200, title), (page.Status, page.Title));
            var map = MapOf(page);
            Assert.Equal($"{TaxiHost.MapOfClients}/style/taxi-{language}", map["map-style"]);
            Assert.Equal(("33.5138", "36.2765", "11.5"), (map["lat"], map["lng"], map["zoom"]));
            Assert.Equal(("5", "19"), (map["smallest-zoom"], map["largest-zoom"]));
            Assert.Equal((title, nearer), (map["text-map"], map["text-zoom-in"]));
            Assert.Equal(("[]", "", ""), (map["markers"], map["line"], map["pick-lat"]));
            Assert.Equal(PanelFiles.Library, map["library"]);
            // Without a script the page says so by itself.
            Assert.Matches($"""<p class="wrong">{Regex.Escape(notShown)}[^<]+</p>""", WebUtility.HtmlDecode(page.Html));
            Assert.Contains($"""<script type="module" src="{PanelFiles.Script}"></script>""", page.Html, StringComparison.Ordinal);
            Assert.Contains($"""<link rel="stylesheet" href="{PanelFiles.LibraryStyle}">""", page.Html, StringComparison.Ordinal);
        }
    }

    // The trial page

    [Theory]
    [InlineData("Testing")]
    [InlineData("Staging")]
    [InlineData("Production")]
    public async Task The_trial_page_is_unknown_outside_Development(string environment)
    {
        await using var host = server.Staff.Start(builder =>
        {
            builder.UseEnvironment(environment);
            SilentSmsProvider.AddTo(builder);
        });
        using var browser = await server.BrowserOfAsync(await server.Staff.JoinAsync("SystemAdmin"), host);

        Assert.Equal((404, "غير موجود"), ((await browser.GetAsync(Trial)).Status, browser.Page.Title));
    }

    [Fact]
    public async Task The_trial_page_gives_the_values_of_its_query_to_the_map_and_none_to_the_log()
    {
        var log = new CapturedLog();
        await using var host = Development(log.AddTo);
        using var browser = await server.BrowserOfAsync(await server.Staff.JoinAsync("SystemAdmin"), host);
        const string Line = "_a~s_Aom~`dAr@e@";

        var page = await browser.OpenAsync(
            $"{Trial}?place=33.527184,36.291357&zoom=14.5&marker=start,33.527184,36.291357,{Uri.EscapeDataString("البداية, هنا")}"
            + $"&marker=vehicle,33.5,36.3,2&line={Uri.EscapeDataString(Line)}");

        Assert.Equal((200, "تجربة الخريطة"), (page.Status, page.Title));
        Assert.Contains("تعذّر عرض الخريطة.", WebUtility.HtmlDecode(page.Html), StringComparison.Ordinal);
        var map = MapOf(page);
        Assert.Equal(("33.527184", "36.291357", "14.5", Line), (map["lat"], map["lng"], map["zoom"], map["line"]));
        Assert.Equal(("lat", "lng"), (map["pick-lat"], map["pick-lng"]));
        using var markers = JsonDocument.Parse(map["markers"]);
        Assert.Equal(
            [("start", 33.527184, 36.291357, "البداية, هنا"), ("vehicle", 33.5, 36.3, "2")],
            markers.RootElement.EnumerateArray().Select(marker => (
                marker.GetProperty("kind").GetString()!, marker.GetProperty("lat").GetDouble(),
                marker.GetProperty("lng").GetDouble(), marker.GetProperty("text").GetString()!)));

        // The two fields stay without a script, and the form is one like every other.
        Assert.All(["lat", "lng"], name => Assert.Equal(("number", name, ""), (
            Page.Attribute(page.Input(name), "type"), Page.Attribute(page.Input(name), "id"), Page.Attribute(page.Input(name), "value") ?? "")));
        page = await browser.SendAsync(null, ("lat", "33.498263"), ("lng", "36.318475"));
        Assert.Contains("المكان المختار: 33.498263, 36.318475", Spaces().Replace(page.Text, " "), StringComparison.Ordinal);
        Assert.Equal(("33.498263", "36.318475"), (MapOf(page)["lat"], MapOf(page)["lng"]));

        var lines = string.Join('\n', log.Lines);
        Assert.Contains("admin/map/trial", lines, StringComparison.Ordinal);
        Assert.All(["33.527184", "36.291357", "33.498263", "36.318475"], place => Assert.DoesNotContain(place, lines, StringComparison.Ordinal));
    }

    // The areas and the drawing

    [Theory]
    [InlineData("ar", "النقطة", "حذف النقطة المختارة", "حذف أحدث نقطة", "البدء من جديد", "الحدود تتقاطع هنا")]
    [InlineData("en", "Corner", "Remove the chosen corner", "Remove the newest corner", "Start again", "The border crosses itself here")]
    public async Task The_page_gives_the_areas_and_the_drawing_to_the_map(
        string language, string corner, string remove, string undo, string clear, string crossing)
    {
        await using var host = Development();
        using var browser = await server.BrowserOfAsync(await server.Staff.JoinAsync("SystemAdmin"), host);
        await browser.OpenAsync("/admin");
        await browser.SendAsync("/admin/language", ("language", language));
        const string Areas = "area=active,33.5 36.2;33.6 36.2;33.6 36.3,وسط, المدينة&area=beside,-33.5 36.2;-33.6 36.2;-33.6 -36.3,\"North\"&area=active,33.5 36.2,x";

        var page = await browser.OpenAsync($"{Trial}?{Areas}&draw=33.5 36.25;33.55 36.25;33.52,36.28&crossing=33.51,36.26");

        var map = MapOf(page);
        using (var areas = JsonDocument.Parse(map["areas"]))
        {
            Assert.Equal(
                [("active", "وسط, المدينة", "33.5 36.2, 33.6 36.2, 33.6 36.3"), ("beside", "\"North\"", "-33.5 36.2, -33.6 36.2, -33.6 -36.3")],
                areas.RootElement.EnumerateArray().Select(area => (
                    area.GetProperty("kind").GetString()!, area.GetProperty("text").GetString()!, PlacesOf(area.GetProperty("line").GetString()!))));
        }

        Assert.Equal(("corners", "33.51 36.26"), (map["draw"], PlacesOf(map["crossing"])));
        // It opens at the area that is drawn, and a click picks no place.
        Assert.Equal("33.5 36.25, 33.55 36.25, 33.52 36.28", PlacesOf(map["fits"]));
        Assert.Equal(("", ""), (map["pick-lat"], map["pick-lng"]));
        Assert.Equal((corner, crossing), (map["text-corner"], map["text-crossing"]));
        // The buttons wait for the script, and the field does not.
        var tools = Regex.Match(page.Html, """<div class="map-tools" hidden>.*?</div>""", RegexOptions.Singleline).Value;
        Assert.Equal(
            [("remove", remove), ("undo", undo), ("clear", clear)],
            Regex.Matches(tools, """<button type="button" class="second" data-do="(\w+)">([^<]*)</button>""")
                .Select(button => (button.Groups[1].Value, WebUtility.HtmlDecode(button.Groups[2].Value))));
        Assert.Equal("33.500000, 36.250000\n33.550000, 36.250000\n33.520000, 36.280000", page.Value("corners"));

        page = await browser.SendAsync(null, ("corners", "٣٣٫٥"));
        Assert.Equal((200, ""), (page.Status, page.Value("corners")));
        page = await browser.SendAsync(null, ("corners", "٣٣.٥، ٣٦.٢\r\n33.6 36.2\r\n33.6,36.3"));
        Assert.Equal("33.5 36.2, 33.6 36.2, 33.6 36.3", PlacesOf(MapOf(page)["fits"]));
    }

    [Fact]
    public async Task A_drawing_without_a_corner_opens_at_all_areas_and_without_an_area_at_the_first_view()
    {
        await using var host = Development();
        using var browser = await server.BrowserOfAsync(await server.Staff.JoinAsync("SystemAdmin"), host);
        const string Areas = "area=active,33.5 36.2;33.6 36.2;33.6 36.3,x&area=inactive,34.5 36.2;34.6 36.2;34.6 36.3,y";

        var map = MapOf(await browser.OpenAsync($"{Trial}?{Areas}&draw="));
        Assert.Equal(("corners", ""), (map["draw"], map["crossing"]));
        Assert.Equal("33.5 36.2, 33.6 36.2, 33.6 36.3, 34.5 36.2, 34.6 36.2, 34.6 36.3", PlacesOf(map["fits"]));
        // An address that names a place says where to begin.
        Assert.Equal("", MapOf(await browser.OpenAsync($"{Trial}?{Areas}&place=33.5,36.3"))["fits"]);

        map = MapOf(await browser.OpenAsync($"{Trial}?draw="));
        Assert.Equal(("", "33.5138", "36.2765"), (map["fits"], map["lat"], map["lng"]));
        Assert.DoesNotContain("map-tools", (await browser.OpenAsync(Trial)).Html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_map_opens_in_the_middle_of_the_active_zones_within_one_minute()
    {
        var (_, browser) = await server.SignInAsync("Auditor");
        using (browser)
        {
            Assert.Equal("33.5138", MapOf(await browser.OpenAsync(PanelRoutes.Map))["lat"]);
            await server.Staff.ExecuteAsync(
                """
                INSERT INTO catalog.zones (id, border, is_active, created_at, updated_at, row_version, name_arabic, name_arabic_form)
                VALUES (gen_random_uuid(), ST_GeomFromText('POLYGON((37.1 36.1,37.2 36.1,37.2 36.3,37.1 36.3,37.1 36.1))', 4326)::geography, true, now(), now(), 1, 'وسط', 'وسط')
                """);
            server.Staff.Clock.Advance(TimeSpan.FromMinutes(1));

            var map = MapOf(await browser.OpenAsync(PanelRoutes.Map));

            Assert.InRange(double.Parse(map["lat"], CultureInfo.InvariantCulture), 36.199, 36.201);
            Assert.InRange(double.Parse(map["lng"], CultureInfo.InvariantCulture), 37.149, 37.151);
            Assert.Equal("11.5", map["zoom"]);
        }
    }

    [Theory]
    [InlineData("place=91,36.3&zoom=99&marker=start,33.5,181,x&marker=7,33.5,36.3,x&marker=start,33.5&line=%20%20")]
    [InlineData("place=33.5&zoom=x&marker=&line=_")]
    [InlineData("")]
    public async Task The_trial_page_leaves_out_what_is_wrong(string query)
    {
        await using var host = Development();
        using var browser = await server.BrowserOfAsync(await server.Staff.JoinAsync("SystemAdmin"), host);

        var map = MapOf(await browser.OpenAsync($"{Trial}?{query}"));

        Assert.Equal(("33.5138", "36.2765", "11.5"), (map["lat"], map["lng"], map["zoom"]));
        Assert.Equal(("[]", ""), (map["markers"], map["line"]));
    }

    private TaxiHost Development(Action<IWebHostBuilder>? more = null) => server.Staff.Start(builder =>
    {
        builder.UseEnvironment("Development");
        more?.Invoke(builder);
    });

    /// <summary>The places of a line that the script reads.</summary>
    internal static string PlacesOf(string line) => string.Join(", ", RouteLine.Read(line));

    /// <summary>The attributes of the element of the map, without <c>data-</c>.</summary>
    internal static Dictionary<string, string> MapOf(Page page) =>
        Values().Matches(MapElement().Match(page.Html).Value).ToDictionary(match => match.Groups[1].Value, match => WebUtility.HtmlDecode(match.Groups[2].Value));

    [GeneratedRegex("""<script(?![^>]*\ssrc=)|<script[^>]*>\s*[^\s<]|<style|\sstyle=|\son[a-z]+=|javascript:""", RegexOptions.IgnoreCase)]
    private static partial Regex TextOfAScript();

    [GeneratedRegex("""<div class="map"[^>]*>""")]
    private static partial Regex MapElement();

    [GeneratedRegex(@"\sdata-([a-z-]+)=""([^""]*)""")]
    private static partial Regex Values();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
