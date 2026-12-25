using System.Text.Json;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Staff;
using Taxi.Modules.Admin.Application;
using Taxi.Modules.Catalog.Application;
using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Panel;

/// <summary>
/// The page of S-A-12 with its form: AC-14-q, and AC-14-n and AC-14-o for a zone. No script runs here, so
/// nothing of this speaks of the drawing. Every test begins without a zone.
/// </summary>
public sealed class ZonePageTests(PanelServer server) : IClassFixture<PanelServer>, IAsyncLifetime
{
    private const string Zones = "/admin/zones";

    /// <summary>Six corners around the middle of Aleppo, and a border that crosses itself.</summary>
    private const string Six = "36.17, 37.1\r\n36.17, 37.17\r\n36.2, 37.2\r\n36.23, 37.17\r\n36.23, 37.1\r\n36.2, 37.07";
    private const string Crossing = "36.2, 37.1\n36.2, 37.2\n36.3, 37.1\n36.3, 37.2";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await server.Staff.ExecuteAsync("DELETE FROM catalog.zones");

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Theory]
    [InlineData(Six)]
    [InlineData("36.17 37.1\n36.17 37.17\n36.2 37.2\n36.23 37.17\n36.23 37.1\n36.2 37.07\n")]
    [InlineData("٣٦.١٧، ٣٧.١\r\n٣٦.١٧، ٣٧.١٧\r\n٣٦.٢، ٣٧.٢\r\n٣٦.٢٣، ٣٧.١٧\r\n٣٦.٢٣، ٣٧.١\r\n٣٦.٢، ٣٧.٠٧")]
    [InlineData("۳۶.۱۷ ۳۷.۱\n\n36.170000,37.170000\n 36.2 ، 37.2 \n36.23,37.17\n36.23\t37.1\n36.2, 37.07")]
    public async Task A_zone_whose_corners_are_typed_is_saved_and_covers_a_point(string corners)
    {
        var (_, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            var page = await browser.OpenAsync((await browser.OpenAsync(Zones)).LinkOf("منطقة جديدة")!);
            Assert.Equal((200, "منطقة جديدة", "", "on"), (page.Status, page.Title, page.Value("corners"), page.Value("active")));

            var answer = await browser.SaveAsync(("nameArabic", "وسط"), ("nameEnglish", ""), ("corners", corners));

            Assert.Equal((303, Zones + "?done=added"), (answer.Status, answer.Location));
            // F-15/AC-7
            Assert.Equal([new("وسط", null)], (await CoveringAsync(new(36.2, 37.15))).Select(zone => zone.Names));
            Assert.Empty(await CoveringAsync(new(36.16, 37.13)));
            page = await browser.OpenAsync(Zones);
            Assert.Equal([["وسط", "6", "59.877", "لا يوجد", "مفعّل إيقاف"]], page.Rows);

            // The form writes them in one way, and a save of the same is no change.
            page = await browser.OpenAsync(page.LinkOf("وسط")!);
            Assert.Equal(
                "36.170000, 37.100000\n36.170000, 37.170000\n36.200000, 37.200000\n36.230000, 37.170000\n36.230000, 37.100000\n36.200000, 37.070000",
                page.Value("corners"));
            Assert.Equal((303, "1"), ((await browser.SaveAsync()).Status, (await browser.OpenAsync(page.Address)).Value("rowVersion")));
        }
    }

    [Fact]
    public async Task The_map_gets_every_zone_with_its_look_whatever_the_list_shows()
    {
        await server.Staff.AddAsync(CatalogCalls.ZoneForm([new(36.19, 37.15), new(36.19, 37.25), new(36.21, 37.25), new(36.21, 37.15)], "شرق", isActive: false));
        // The map gets the oldest zone first.
        server.Staff.Clock.Advance(TimeSpan.FromSeconds(1));
        var centre = await server.Staff.AddAsync(CatalogCalls.ZoneForm([new(36.17, 37.1), new(36.17, 37.17), new(36.2, 37.2)], "وسط", "Centre <1>"));
        server.Staff.Clock.Advance(TimeSpan.FromSeconds(1));
        for (var number = 1; number <= 10; number++)
        {
            await server.Staff.AddAsync(CatalogCalls.ZoneForm([new(33, 36 + number), new(33, 36.1 + number), new(33.1, 36.1 + number)], $"بعيد {number}"));
        }

        await server.Staff.ChangeSettingAsync(PanelSettings.PageSize, "10");
        var (_, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            var page = await browser.OpenAsync(Zones);
            await server.Staff.ChangeSettingAsync(PanelSettings.PageSize, "25");
            Assert.Equal(10, page.Rows.Count);
            var areas = AreasOf(page);
            Assert.Equal(12, areas.Count);
            Assert.Equal(("inactive", "شرق", "36.19 37.15, 36.19 37.25, 36.21 37.25, 36.21 37.15"), areas[0]);
            Assert.Equal(("active", "وسط", "36.17 37.1, 36.17 37.17, 36.2 37.2"), areas[1]);
            Assert.Equal("", MapPageTests.MapOf(page)["draw"]);

            // Each one names the other, also when the list shows only one of them.
            Assert.Equal(
                [["وسط", "3", "10.487", "شرق", "مفعّل إيقاف"]], (await browser.OpenAsync(Zones + "?text=centre")).Rows);
            Assert.Equal([["شرق", "4", "19.959", "وسط", "موقوف تفعيل"]], (await browser.OpenAsync(Zones + "?active=no")).Rows);
            Assert.Equal(12, AreasOf(browser.Page).Count);

            // A form draws its zone beside all the other ones, and opens at it.
            var map = MapPageTests.MapOf(page = await browser.OpenAsync($"{Zones}/{centre}"));
            Assert.Equal(("corners", "", "36.17 37.1, 36.17 37.17, 36.2 37.2"), (map["draw"], map["crossing"], MapPageTests.PlacesOf(map["fits"])));
            Assert.Equal(11, AreasOf(page).Count);
            Assert.All(AreasOf(page), area => Assert.Equal("beside", area.Kind));
            Assert.DoesNotContain(AreasOf(page), area => area.Text == "وسط");
            map = MapPageTests.MapOf(page = await browser.OpenAsync(Zones + "/new"));
            Assert.Equal((12, 4 + (11 * 3)), (AreasOf(page).Count, MapPageTests.PlacesOf(map["fits"]).Split(',').Length));

            // In English a zone without an English name keeps its Arabic one.
            await browser.SendAsync("/admin/language", ("language", "en"));
            page = await browser.OpenAsync(Zones + "?text=centre");
            Assert.Equal([["Centre <1>", "3", "10.487", "شرق", "Active Switch off"]], page.Rows);
            Assert.Equal(["شرق", "Centre <1>"], AreasOf(page).Take(2).Select(area => area.Text));
            Assert.DoesNotContain("<1>", page.Html, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("ar", "لا توجد منطقة مفعّلة، لذلك لا يمكن أن تبدأ أي رحلة. أضف منطقة أو فعّل واحدة.")]
    [InlineData("en", "No zone is active, so no trip can start. Add a zone, or switch one on.")]
    public async Task The_page_says_that_no_trip_can_start_while_no_zone_is_active(string language, string warning)
    {
        var (_, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            await browser.OpenAsync("/admin");
            await browser.SendAsync("/admin/language", ("language", language));

            var page = await browser.OpenAsync(Zones);
            Assert.Contains(warning, page.Text, StringComparison.Ordinal);
            // Above the map and the list.
            Assert.True(page.Html.IndexOf("role=\"alert\"", StringComparison.Ordinal) < page.Html.IndexOf("class=\"map\"", StringComparison.Ordinal));

            var id = await server.Staff.AddAsync(CatalogCalls.ZoneForm([new(36.17, 37.1), new(36.17, 37.17), new(36.2, 37.2)], isActive: false));
            Assert.Contains(warning, (await browser.OpenAsync(Zones)).Text, StringComparison.Ordinal);

            await browser.SendAsync($"{Zones}/{id}/active", ("active", "on"));
            Assert.DoesNotContain(warning, (await browser.OpenAsync(Zones)).Text, StringComparison.Ordinal);

            await browser.SendAsync($"{Zones}/{id}/active", ("active", ""));
            Assert.Contains(warning, (await browser.OpenAsync(Zones)).Text, StringComparison.Ordinal);
            await server.Staff.ChangeSettingAsync(CatalogSettings.ServiceAreaRequired, "off");
            Assert.DoesNotContain(warning, (await browser.OpenAsync(Zones)).Text, StringComparison.Ordinal);
            await server.Staff.ChangeSettingAsync(CatalogSettings.ServiceAreaRequired, "on");
        }
    }

    [Theory]
    [InlineData("ar", "حدود المنطقة تتقاطع حدود المنطقة تتقاطع أو تتلامس مع نفسها. انقل النقاط القريبة من هذا الموضع.")]
    [InlineData("en", "The border crosses itself The border of the zone crosses or touches itself. Move the corners near that place.")]
    public async Task A_border_that_crosses_itself_comes_back_with_the_form_and_the_place(string language, string words)
    {
        var id = await server.Staff.AddAsync(CatalogCalls.ZoneForm([new(36.17, 37.1), new(36.17, 37.17), new(36.2, 37.2)], "وسط", "Centre"));
        var (_, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            await browser.OpenAsync("/admin");
            await browser.SendAsync("/admin/language", ("language", language));
            foreach (var address in (string[])[Zones + "/new", $"{Zones}/{id}"])
            {
                await browser.OpenAsync(address);

                // F-15/AC-8
                var page = await browser.SaveAsync(("nameArabic", "شمال"), ("nameEnglish", "North"), ("corners", Crossing), ("active", null));

                Assert.Equal((400, "شمال", "North", Crossing, null), (page.Status, page.Value("nameArabic"), page.Value("nameEnglish"), page.Value("corners"), page.Value("active")));
                Assert.Equal(words, page.Refusal);
                var map = MapPageTests.MapOf(page);
                Assert.Equal(
                    ("36.25 37.15", "36.2 37.1, 36.2 37.2, 36.3 37.1, 36.3 37.2"),
                    (MapPageTests.PlacesOf(map["crossing"]), MapPageTests.PlacesOf(map["fits"])));
                Assert.Equal(MapPageTests.PolicyWithMap, Assert.Single(page.Headers.GetValues("Content-Security-Policy")));
            }

            Assert.Equal("36.17 37.1, 36.17 37.17, 36.2 37.2", Assert.Single(AreasOf(await browser.OpenAsync(Zones))).Line);
        }
    }

    [Fact]
    public async Task Every_other_limit_of_a_border_marks_the_field()
    {
        var (_, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            await browser.OpenAsync(Zones + "/new");
            await ShowsAsync("", "هذا الحقل مطلوب.");
            await ShowsAsync("36.17, 37.1\n36.17, 37.17", "لحدود المنطقة من 3 إلى 500 نقطة.");
            await ShowsAsync("36.17, 37.1\n36.17, 37.100001\n36.2, 37.2", "المسافة بين النقطة 1 والنقطة التي تليها يجب أن تكون من 1 متر إلى 50 كم.");
            await ShowsAsync("36.2, 37.1\n36.2, 37.1001\n36.2001, 37.1001", "مساحة المنطقة يجب ألا تقل عن 1000 متر مربع.");
            await ShowsAsync("36.2, 37.1\nCinema <b>\n36.2001, 37.1001", "السطر 2 ليس نقطة.", startsWith: true);
            Assert.Equal([0L], await server.Staff.QueryAsync<long>("SELECT count(*) FROM catalog.zones"));

            async Task ShowsAsync(string corners, string words, bool startsWith = false)
            {
                var page = await browser.SaveAsync(("nameArabic", "شمال"), ("corners", corners));
                Assert.Equal((400, "شمال", corners), (page.Status, page.Value("nameArabic"), page.Value("corners")));
                Assert.Equal(words, startsWith ? page.ErrorOf("corners")![..words.Length] : page.ErrorOf("corners"));
                Assert.Equal("", MapPageTests.MapOf(page)["crossing"]);
                Assert.DoesNotContain("<b>", page.Html[page.Html.IndexOf("<main", StringComparison.Ordinal)..], StringComparison.Ordinal);
            }
        }
    }

    [Fact]
    public async Task A_stale_save_shows_the_newer_border_and_the_next_one_works()
    {
        var id = await server.Staff.AddAsync(CatalogCalls.ZoneForm([new(36.17, 37.1), new(36.17, 37.17), new(36.2, 37.2)], "وسط"));
        var (_, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            var stale = await browser.OpenAsync($"{Zones}/{id}");
            Assert.Equal(303, (await browser.SaveAsync(("corners", Six))).Status);

            browser.Return(stale);
            var page = await browser.SaveAsync(("corners", "33, 36\n33, 36.1\n33.1, 36.1"));

            Assert.Equal((409, 6), (page.Status, page.Value("corners")!.Split('\n').Length));
            Assert.StartsWith("تغيّر السجل", page.Refusal, StringComparison.Ordinal);
            Assert.Equal(6, MapPageTests.PlacesOf(MapPageTests.MapOf(page)["fits"]).Split(',').Length);
            Assert.Equal(MapPageTests.PolicyWithMap, Assert.Single(page.Headers.GetValues("Content-Security-Policy")));
            Assert.Equal(303, (await browser.SaveAsync(("corners", "33, 36\n33, 36.1\n33.1, 36.1"))).Status);

            // The question before a deletion has no map.
            page = await browser.OpenAsync($"{Zones}/{id}/delete");
            Assert.DoesNotContain("class=\"map\"", page.Html, StringComparison.Ordinal);
            Assert.Equal((303, Zones + "?done=removed"), (await browser.SendAndStayAsync($"{Zones}/{id}/delete") is var answer ? answer.Status : 0, answer.Location));
            Assert.Equal([0L], await server.Staff.QueryAsync<long>("SELECT count(*) FROM catalog.zones"));
        }
    }

    [Fact]
    public async Task Who_may_only_see_gets_the_zone_on_a_map_and_no_drawing()
    {
        await server.Staff.AddAsync(CatalogCalls.ZoneForm([new(33, 36), new(33, 36.1), new(33.1, 36.1)], "بعيد"));
        var id = await server.Staff.AddAsync(CatalogCalls.ZoneForm([new(36.17, 37.1), new(36.17, 37.17), new(36.2, 37.2)], "وسط", isActive: false));
        var (_, browser) = await server.SignInWithAsync(Permissions.Catalog.ServiceTypeView);
        using (browser)
        {
            var page = await browser.OpenAsync($"{Zones}/{id}");

            Assert.Equal(
                (200, "وسط", "لا يوجد", "36.170000, 37.100000 36.170000, 37.170000 36.200000, 37.200000", "موقوف"),
                (page.Status, page.Values[0], page.Values[1], page.Values[2], page.Values[3]));
            Assert.Equal([("inactive", "وسط", "36.17 37.1, 36.17 37.17, 36.2 37.2")], AreasOf(page));
            Assert.Equal("", MapPageTests.MapOf(page)["draw"]);
            Assert.DoesNotContain("map-tools", page.Html, StringComparison.Ordinal);
            Assert.DoesNotContain(page.Forms, form => form.IsInTheMiddle);
            Assert.Equal(2, AreasOf(await browser.OpenAsync(Zones)).Count);
        }
    }

    /// <summary>What the map gets: the look, the text and the corners of each area.</summary>
    private static List<(string Kind, string Text, string Line)> AreasOf(Page page)
    {
        using var areas = JsonDocument.Parse(MapPageTests.MapOf(page)["areas"]);
        return [.. areas.RootElement.EnumerateArray().Select(area => (
            area.GetProperty("kind").GetString()!,
            area.GetProperty("text").GetString()!,
            MapPageTests.PlacesOf(area.GetProperty("line").GetString()!)))];
    }

    private Task<IReadOnlyList<ZoneInfo>> CoveringAsync(GeoPoint point) =>
        server.Staff.CallAsync<IZones, IReadOnlyList<ZoneInfo>>(zones => zones.ListCoveringAsync(point, Cancellation));
}
