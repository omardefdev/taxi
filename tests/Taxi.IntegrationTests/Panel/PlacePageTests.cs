using System.Text.Json;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Staff;
using Taxi.Modules.Admin.Application;
using Taxi.Modules.Catalog.Application.Search;
using Taxi.Shared.Maps;
using Taxi.Shared.Panel;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Panel;

/// <summary>
/// The page of S-A-14 with its form, AC-14-r, and the links of the home page. No script runs here: the
/// numbers that a click writes are typed. Every test begins without a place.
/// </summary>
public sealed class PlacePageTests(PanelServer server) : IClassFixture<PanelServer>, IAsyncLifetime
{
    private const string Places = "/admin/places";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await server.Staff.ExecuteAsync("DELETE FROM catalog.places");
        // The copy for the search is old then.
        server.Staff.Clock.Advance(TimeSpan.FromMinutes(1));
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task A_place_is_added_changed_and_removed_and_the_search_follows()
    {
        var (_, browser) = await server.SignInAsync("CustomerService");
        using (browser)
        {
            var page = await browser.OpenAsync((await browser.OpenAsync(Places)).LinkOf("مكان جديد")!);
            Assert.Equal((200, "مكان جديد", "", ""), (page.Status, page.Title, page.Value("lat"), page.Value("lng")));
            var map = MapPageTests.MapOf(page);
            Assert.Equal(("lat", "lng", ""), (map["pick-lat"], map["pick-lng"], map["draw"]));

            // As a click writes it, with six decimals.
            var answer = await browser.SaveAsync(("nameArabic", "مشفى  النور"), ("nameEnglish", ""), ("lat", "33.513800"), ("lng", "-36.276512"));
            Assert.Equal((303, Places + "?done=added"), (answer.Status, answer.Location));
            Assert.Equal(["مشفى النور 33.5138 -36.276512"], await SearchAsync("نور"));

            page = await browser.OpenAsync(Places + "?done=added");
            Assert.Equal(("أُضيف السجل.", 1), (page.Notice, page.Rows.Count));
            Assert.Equal(["مشفى النور", "لا يوجد", "33.5138, -36.276512"], page.Rows[0]);

            // The form opens at the place, and the click has the same two fields.
            page = await browser.OpenAsync(page.LinkOf("مشفى النور")!);
            map = MapPageTests.MapOf(page);
            Assert.Equal(("33.5138", "-36.276512", "16", "lat"), (map["lat"], map["lng"], map["zoom"], map["pick-lat"]));
            Assert.Equal(("33.5138", "-36.276512"), (page.Value("lat"), page.Value("lng")));
            var stale = page;
            Assert.Equal((303, Places + "?done=changed"), (await browser.SaveAsync(("nameArabic", "مشفى الأمل"), ("nameEnglish", "Hope")) is var saved ? saved.Status : 0, saved.Location));
            Assert.Empty(await SearchAsync("نور"));
            Assert.Equal(["مشفى الأمل 33.5138 -36.276512"], await SearchAsync("الامل"));

            browser.Return(stale);
            page = await browser.SaveAsync(("lat", "35"));
            Assert.Equal((409, "مشفى الأمل", "Hope", "33.5138"), (page.Status, page.Value("nameArabic"), page.Value("nameEnglish"), page.Value("lat")));
            Assert.StartsWith("تغيّر السجل", page.Refusal, StringComparison.Ordinal);
            Assert.Equal(303, (await browser.SaveAsync(("lat", "35"))).Status);

            // A question that is older than a change is asked again.
            var address = stale.Address + "/delete";
            var asked = await browser.OpenAsync(address);
            Assert.Equal(["مشفى الأمل", "Hope", "35", "-36.276512"], asked.Values);
            Assert.DoesNotContain("class=\"map\"", asked.Html, StringComparison.Ordinal);
            await browser.OpenAsync(stale.Address);
            await browser.SaveAsync(("nameEnglish", "Hope Hospital"));
            browser.Return(asked);
            page = await browser.SendAndStayAsync(address);
            Assert.Equal((409, "Hope Hospital"), (page.Status, page.Values[1]));
            answer = await browser.SendAndStayAsync(address);
            Assert.Equal((303, Places + "?done=removed"), (answer.Status, answer.Location));
            Assert.Empty(await SearchAsync("الامل"));
            Assert.Equal(404, (await browser.OpenAsync(stale.Address)).Status);
        }
    }

    [Theory]
    [InlineData("", "", "هذا الحقل مطلوب.", "هذا الحقل مطلوب.")]
    [InlineData("33.5", "", null, "هذا الحقل مطلوب.")]
    [InlineData("90.000001", "-180.5", "القيمة المسموحة من -90 إلى 90.", "القيمة المسموحة من -180 إلى 180.")]
    [InlineData("33,5", "NaN", "القيمة ليست بالصيغة الصحيحة.", "القيمة ليست بالصيغة الصحيحة.")]
    [InlineData("1e1", "36.2", "القيمة ليست بالصيغة الصحيحة.", null)]
    public async Task A_wrong_point_marks_its_number_beside_the_wrong_name(string lat, string lng, string? wrongLat, string? wrongLng)
    {
        var (_, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            await browser.OpenAsync(Places + "/new");
            var page = await browser.SaveAsync(("nameArabic", ""), ("nameEnglish", "Hope"), ("lat", lat), ("lng", lng));

            Assert.Equal((400, "Hope", lat, lng), (page.Status, page.Value("nameEnglish"), page.Value("lat"), page.Value("lng")));
            Assert.Equal(("هذا الحقل مطلوب.", wrongLat, wrongLng), (page.ErrorOf("nameArabic"), page.ErrorOf("lat"), page.ErrorOf("lng")));
            Assert.Equal(MapPageTests.PolicyWithMap, Assert.Single(page.Headers.GetValues("Content-Security-Policy")));
            Assert.Equal([0L], await server.Staff.QueryAsync<long>("SELECT count(*) FROM catalog.places"));
        }
    }

    [Fact]
    public async Task The_list_is_filtered_by_a_part_of_a_name_and_its_map_has_the_rows_of_the_page()
    {
        for (var number = 11; number <= 22; number++)
        {
            await server.AddPlaceAsync($"محطّة {number}", $"Station {number}%", lat: 33 + (number / 100d));
        }

        await server.AddPlaceAsync("أ مكتب");
        await server.Staff.ChangeSettingAsync(PanelSettings.PageSize, "10");
        var (_, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            var first = await browser.OpenAsync(Places);
            // By the Arabic name, and no more rows than the setting says.
            Assert.Equal(10, first.Rows.Count);
            Assert.Equal(["أ مكتب", "محطّة 11"], first.Rows.Take(2).Select(row => row[0]));
            Assert.Equal(first.Rows.Select(row => row[0]), MarkersOf(first));

            // Without the mark of a vowel, in both forms of the digits, and a percent sign is a percent sign.
            var page = await browser.OpenAsync($"{Places}?text={Uri.EscapeDataString("محطة ٢")}");
            Assert.Equal(["محطّة 20", "محطّة 21", "محطّة 22"], page.Rows.Select(row => row[0]));
            Assert.Equal("محطة ٢", page.Value("text"));
            Assert.Equal(["محطّة 13"], (await browser.OpenAsync($"{Places}?text=STATION%2013%25")).Rows.Select(row => row[0]));
            page = await browser.OpenAsync($"{Places}?text=%25&page=2");
            Assert.Equal(["محطّة 21", "محطّة 22"], page.Rows.Select(row => row[0]));
            Assert.Equal(["محطّة 21", "محطّة 22"], MarkersOf(page));
            Assert.Equal("33.21 36.2, 33.22 36.2", MapPageTests.PlacesOf(MapPageTests.MapOf(page)["fits"]));
            Assert.Equal("لا يوجد سجل يطابق التصفية.", (await browser.OpenAsync($"{Places}?text=_")).Notice);

            await browser.SendAsync("/admin/language", ("language", "en"));
            page = await browser.OpenAsync($"{Places}?page=99");
            Assert.Equal(["Station 20%", "Station 21%", "Station 22%"], MarkersOf(page));
        }

        await server.Staff.ChangeSettingAsync(PanelSettings.PageSize, "25");
    }

    [Theory]
    [InlineData("ar", "جدول الأماكن ممتلئ لا يتسع الجدول لمكان آخر.")]
    [InlineData("en", "The places table is full The table takes no more places.")]
    public async Task A_full_table_is_a_page_with_the_words_of_its_code(string language, string words)
    {
        await server.Staff.ExecuteAsync(
            $"""
            INSERT INTO catalog.places (id, name_arabic, point, created_at, updated_at, row_version)
            SELECT gen_random_uuid(), 'مكان ' || n, ST_SetSRID(ST_MakePoint(36, 33), 4326)::geography, now(), now(), 1 FROM generate_series(1, {IPlaces.Most}) n
            """);
        var (_, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            await browser.OpenAsync("/admin");
            await browser.SendAsync("/admin/language", ("language", language));
            await browser.OpenAsync(Places + "/new");

            var page = await browser.SaveAsync(("nameArabic", "مكتب"), ("lat", "33.5"), ("lng", "36.2"));

            Assert.Equal((409, "مكتب", "33.5"), (page.Status, page.Value("nameArabic"), page.Value("lat")));
            Assert.StartsWith(words, page.Refusal, StringComparison.Ordinal);
            Assert.Equal([(long)IPlaces.Most], await server.Staff.QueryAsync<long>("SELECT count(*) FROM catalog.places"));
        }
    }

    [Theory]
    [InlineData("SystemAdmin")]
    [InlineData("OperationsSupervisor")]
    [InlineData("Accountant")]
    [InlineData("CustomerService")]
    [InlineData("Auditor")]
    [InlineData(null)]
    public async Task The_home_page_links_to_what_the_person_may_open_and_to_nothing_else(string? role)
    {
        string[] pages =
            [PanelRoutes.Map, PanelRoutes.ServiceTypes, PanelRoutes.VehicleTypes, PanelRoutes.Vehicles, PanelRoutes.Zones, PanelRoutes.Places];
        var (person, browser) = role is null ? await server.SignInWithAsync(Permissions.Catalog.ZoneManage) : await server.SignInAsync(role);
        using (browser)
        {
            var home = await browser.OpenAsync(PanelRoutes.Home);
            var links = pages.Where(address => home.Html.Contains($"<a href=\"{address}\">", StringComparison.Ordinal)).ToList();

            Assert.Empty(await server.RefusalsAsync(person));
            var open = new List<string>();
            foreach (var address in pages)
            {
                if ((await browser.GetAsync(address)).Status == 200)
                {
                    open.Add(address);
                }
            }

            Assert.Equal(open, links);
            Assert.Equal(role switch { "SystemAdmin" or "OperationsSupervisor" or "CustomerService" => 6, null => 2, _ => 5 }, links.Count);
        }
    }

    /// <summary>The names on the map. Each marker is a place.</summary>
    private static List<string> MarkersOf(Page page)
    {
        using var markers = JsonDocument.Parse(MapPageTests.MapOf(page)["markers"]);
        return [.. markers.RootElement.EnumerateArray().Select(marker =>
            marker.GetProperty("kind").GetString() == "place" ? marker.GetProperty("text").GetString()! : "another kind")];
    }

    /// <summary>What the search of the apps finds among the places of the company.</summary>
    private async Task<List<string>> SearchAsync(string text)
    {
        // No service of the maps answers here, so nothing else can be in the list.
        var found = await server.Staff.CallAsync<PlaceSearch, PlacesFound>(search => search.FindAsync(text, null, Language.Arabic, Cancellation));
        return [.. found.Items.Select(item => $"{item.Name} {item.Place}")];
    }
}
