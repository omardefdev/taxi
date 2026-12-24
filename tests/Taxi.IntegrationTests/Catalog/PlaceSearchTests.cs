using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Catalog.Application.Places;
using Taxi.Modules.Catalog.Application.Search;
using Taxi.Modules.Catalog.Domain;
using Taxi.Modules.Catalog.Infrastructure.Maps;
using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;
using Taxi.Shared.Settings;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>AC-11-p: the search and the name of a point, with a played search service and a table in the memory of the test.</summary>
public sealed class PlaceSearchTests : IAsyncLifetime
{
    private static readonly GeoPoint Square = new(33.513807, 36.276528);
    private static readonly GeoPoint Far = new(36.2021, 37.1343);

    private readonly PlayedTable _table = new();
    private readonly PlayedLimit _limit = new();
    private PlayedMaps _maps = null!;
    private TaxiHost _host = null!;

    public async ValueTask InitializeAsync()
    {
        _maps = await PlayedMaps.StartAsync();
        _host = _maps.Host(services => services.AddSingleton<IPlaceMemory>(_table).AddSingleton<ISettings>(_limit));
    }

    public async ValueTask DisposeAsync()
    {
        await _host.DisposeAsync();
        await _maps.DisposeAsync();
    }

    // The question to the search service

    [Fact]
    public async Task The_service_gets_the_text_the_language_the_position_and_the_kinds_of_places()
    {
        _maps.Search.Reply = PlayedMapService.Recorded("search-of-nothing.json");

        await FindAsync("سَاحة الأمويين & 5+1?", Square);
        await FindAsync("Umayyad", null, Language.English);
        await NameAsync(Square);

        const string Kinds = "&layer=house&layer=street&layer=locality&layer=district&layer=city&layer=other"
            + "&exclude=osm.place.state&exclude=osm.place.district&exclude=osm.place.subdistrict&exclude=osm.natural&exclude=osm.waterway";
        Assert.Equal(
            [
                $"/api?q={Uri.EscapeDataString("ساحه الامويين & 5+1?")}&lang=ar&limit=10{Kinds}&lat=33.513807&lon=36.276528&zoom=12&location_bias_scale=0.4",
                $"/api?q=Umayyad&lang=en&limit=10{Kinds}",
                $"/reverse?lat=33.513807&lon=36.276528&lang=ar&radius=0.1&limit=1{Kinds}",
            ],
            _maps.Search.Questions);
    }

    /// <summary>The lists of <c>tools/maps.py</c> must try the question that the server asks.</summary>
    [Fact]
    public void The_tool_of_the_maps_asks_the_same_question()
    {
        using var file = JsonDocument.Parse(Repository.Read("maps/search.json"));
        var question = file.RootElement.GetProperty("question");

        Assert.True(file.RootElement.GetProperty("arabic_spellings").GetBoolean());
        Assert.Equal(SearchService.Layers, Words("layer"));
        Assert.Equal(SearchService.Excluded, Words("exclude"));
        Assert.Equal((SearchService.Zoom, SearchService.BiasScale), (question.GetProperty("zoom").GetInt32(), question.GetProperty("location_bias_scale").GetDouble()));

        IEnumerable<string?> Words(string name) => question.GetProperty(name).EnumerateArray().Select(word => word.GetString());
    }

    // The places of the map

    [Fact]
    public async Task A_place_of_the_map_has_its_name_and_says_where_it_is()
    {
        _maps.Search.Reply = PlayedMapService.Recorded("search.json");
        var found = await FindAsync("ساحة الأمويين", Square);

        Assert.True(found.Complete);
        Assert.Equal(["ساحة الأمويين", "ساحة الامويين", "ساحة الأمويين Umayyad Square"], found.Items.Select(item => item.Name));
        Assert.Equal("حي أبو رمانة، بلدية المهاجرين، محافظة دمشق", found.Items[0].Description);
        Assert.Equal(new(33.513796, 36.27658), found.Items[0].Place);

        _maps.Search.Reply = PlayedMapService.Recorded("search-in-english.json");
        found = await FindAsync("Umayyad", Square, Language.English);

        Assert.Equal(
            ["Umayyads Park: شارع زنوبيا, Al-Malki Neighborhood, Al-Muhajerin Municipality, Damascus Governorate", "Umayyad Square: Al-Malki Neighborhood, Al-Muhajerin Municipality, Damascus Governorate"],
            found.Items.Take(2).Select(item => $"{item.Name}: {item.Description}"));
    }

    [Theory]
    [InlineData("""{"name":"صيدلية","street":"شارع بغداد","housenumber":"12","city":"دمشق","state":"دمشق"}""", "صيدلية", "شارع بغداد 12، دمشق")]
    [InlineData("""{"street":"شارع بغداد","housenumber":"12"}""", "شارع بغداد 12", null)]
    [InlineData("""{"name":" ","street":"شارع بغداد","locality":"القصاع"}""", "شارع بغداد", "القصاع")]
    [InlineData("""{"name":"المزة","district":"المزه","city":"المزة"}""", "المزة", null)]
    [InlineData("""{"name":"\u202bشارع بردى\u202c\u200e","district":"حي","locality":"ناحية"}""", "شارع بردى", "حي")]
    [InlineData("""{"housenumber":"12","city":"دمشق"}""", null, null)]
    [InlineData("""{"osm_key":"building"}""", null, null)]
    public async Task A_name_and_a_description_say_nothing_twice(string properties, string? name, string? description)
    {
        _maps.Search.Reply = PlayedMapService.Body(
            HttpStatusCode.OK, $$$"""{"features":[{"properties":{{{properties}}},"geometry":{"coordinates":[36.3,33.5]}}]}""");

        var item = (await FindAsync("مكان")).Items.SingleOrDefault();
        var address = await NameAsync(Square);

        Assert.Equal((name, description), (item?.Name, item?.Description));
        Assert.Equal((name, description, true), (address.Name, address.Description, address.Complete));
    }

    // The two sources together

    [Fact]
    public async Task Places_of_the_company_come_first_and_the_map_does_not_repeat_them()
    {
        _maps.Search.Reply = PlayedMapService.Recorded("search.json");
        // The first one is 6 metres from the first place of the map, and has its name in another spelling.
        _table.Add("ساحه الأمويين", null, Square);
        _table.Add("موقف ساحة الأمويين", "Umayyad stop", Square);
        // The same name in another city hides nothing here.
        _table.Add("ساحة الامويين", null, Far);

        var found = await FindAsync("ساحة الأمويين", Square);

        Assert.Equal(
            ["ساحه الأمويين", "ساحة الامويين", "موقف ساحة الأمويين", "ساحة الأمويين Umayyad Square"],
            found.Items.Where(item => item.Place != new GeoPoint(33.513655, 36.277236)).Select(item => item.Name));
        Assert.All(found.Items.Take(3), item => Assert.Null(item.Description));
        // The street of this name is 68 metres away. It stays.
        Assert.Contains(found.Items, item => item.Place == new GeoPoint(33.513655, 36.277236));
        Assert.True(found.Complete);
    }

    [Fact]
    public async Task Places_of_the_company_are_ordered_by_rank_then_distance_then_name()
    {
        _maps.Search.Reply = PlayedMapService.Recorded("search-of-nothing.json");
        _table.Add("كراج البولمان", "B", new(33.52, 36.28));
        _table.Add("كراج البرامكة", "A", new(33.60, 36.28));
        _table.Add("الكراج", "C", Far);
        _table.Add("موقف كراج", "D", Square);
        _table.Add("موقف كزاج", "E", Square);
        _table.Add("مستشفى", "F", Square);

        Assert.Equal(["C", "B", "A", "D", "E"], await NamesAsync(Square));
        // Without a position the names decide within a rank.
        Assert.Equal(["C", "A", "B", "D", "E"], await NamesAsync(null));
        Assert.Equal(["كراج البرامكة", "كراج البولمان"], (await FindAsync("كراج الب")).Items.Select(item => item.Name).Order(StringComparer.Ordinal));

        async Task<IEnumerable<string>> NamesAsync(GeoPoint? near) =>
            (await FindAsync("كراج", near, Language.English)).Items.Select(item => item.Name);
    }

    [Fact]
    public async Task An_answer_has_no_more_places_than_the_setting_says()
    {
        _maps.Search.Reply = PlayedMapService.Recorded("search.json");
        _limit.Results = 3;
        _table.Add("مطعم الساحة", null, Far);
        _table.Add("مطعم ساحة", null, Far);

        var found = await FindAsync("ساحة");
        Assert.Equal((3, true), (found.Items.Count, found.Complete));
        Assert.Contains("&limit=3&", Assert.Single(_maps.Search.Questions), StringComparison.Ordinal);

        // The table alone fills the answer, so nobody asks the map.
        _table.Add("ساحة", null, Far);
        _table.Add("ساحة", null, Square);
        found = await FindAsync("ساحة");
        Assert.Equal((3, true), (found.Items.Count, found.Complete));
        Assert.Single(_maps.Search.Questions);
    }

    [Fact]
    public async Task A_short_text_asks_no_service_and_a_long_one_is_refused()
    {
        _table.Add("م", null, Square);
        foreach (var text in (string[])["", "م", " م. ", "َُِ", "😀😀😀"])
        {
            var found = await FindAsync(text);
            Assert.Equal((0, true), (found.Items.Count, found.Complete));
        }

        Assert.Empty(_maps.Search.Questions);

        _maps.Search.Reply = PlayedMapService.Recorded("search-of-nothing.json");
        await FindAsync(new string('م', 100));
        var refusal = await Assert.ThrowsAsync<AppException>(() => FindAsync(new string('م', 101)));
        Assert.Equal(CommonErrors.ValidationFailed, refusal.Error);
        Assert.Equal("q", Assert.Single(refusal.Fields!).Key);
        Assert.Single(_maps.Search.Questions);

        _limit.Letters = 1;
        Assert.Single((await FindAsync("م")).Items);
    }

    [Fact]
    public async Task The_language_chooses_the_names()
    {
        _maps.Search.Reply = PlayedMapService.Recorded("search-of-nothing.json");
        _table.Add("مكتب الشركة", "Company office", Square);
        _table.Add("مكتب حلب", null, Far);

        Assert.Equal(["Company office", "مكتب حلب"], (await FindAsync("مكتب", Square, Language.English)).Items.Select(item => item.Name));
        Assert.Equal(["مكتب الشركة"], (await FindAsync("company off", Square)).Items.Select(item => item.Name));
    }

    [Fact]
    public async Task Without_the_search_service_the_places_of_the_company_are_still_there()
    {
        _maps.Search.Reply = PlayedMapService.Status(HttpStatusCode.InternalServerError);
        _table.Add("مكتب الشركة", null, Square);

        var found = await FindAsync("مكتب");
        Assert.Equal((1, false), (found.Items.Count, found.Complete));
        found = await FindAsync("مستشفى");
        Assert.Equal((0, false), (found.Items.Count, found.Complete));
    }

    [Theory]
    [InlineData("""{"features":null}""")]
    [InlineData("""{"message":"x"}""")]
    [InlineData("""{"features":[{"properties":{"name":"x"}}]}""")]
    [InlineData("""{"features":[{"properties":{"name":"x"},"geometry":{"coordinates":[36.3]}}]}""")]
    [InlineData("""{"features":[{"properties":{"name":"x"},"geometry":{"coordinates":[36.3,133.5]}}]}""")]
    public async Task An_answer_without_a_place_on_the_earth_is_a_failure(string body)
    {
        _maps.Search.Reply = PlayedMapService.Body(HttpStatusCode.OK, body);

        Assert.False((await FindAsync("مكان")).Complete);
        Assert.Equal(["Warning Search UnreadableAnswer 200 1"], _maps.Warnings());
    }

    // The name of a point

    [Fact]
    public async Task The_nearest_place_of_the_company_within_50_metres_names_a_point()
    {
        _maps.Search.Reply = PlayedMapService.Recorded("reverse.json");
        // About 45, 22 and 56 metres to the north.
        _table.Add("أبعد", null, new(33.514212, 36.276528));
        _table.Add("مكتب الشركة", "Company office", new(33.514007, 36.276528));
        Assert.Equal("Company office", (await NameAsync(Square, Language.English)).Name);
        Assert.Empty(_maps.Search.Questions);

        _table.Clear();
        _table.Add("أبعد", null, new(33.514312, 36.276528));
        var address = await NameAsync(Square);
        Assert.Equal(("مسلم البارودي", "حي الحجاز، بلدية القنوات، محافظة دمشق", true), (address.Name, address.Description, address.Complete));
    }

    [Fact]
    public async Task A_house_without_a_name_has_its_street_and_its_number()
    {
        _maps.Search.Reply = PlayedMapService.Recorded("reverse-of-a-house.json");

        var address = await NameAsync(new(33.5022, 36.27625));

        Assert.Equal(("شارع حسن سمرة 232", "حي كفر سوسة البلد، بلدية كفر سوسة، محافظة دمشق"), (address.Name, address.Description));
    }

    [Fact]
    public async Task A_point_far_from_everything_has_no_name_and_a_failure_says_so()
    {
        _maps.Search.Reply = PlayedMapService.Recorded("reverse-in-the-desert.json");
        var address = await NameAsync(new(34.2, 38.9));
        Assert.Equal((null, null, true), (address.Name, address.Description, address.Complete));

        _maps.Search.Reply = PlayedMapService.Break();
        address = await NameAsync(new(34.2, 38.9));
        Assert.Equal((null, null, false), (address.Name, address.Description, address.Complete));

        // A place of the company needs no service.
        _table.Add("استراحة", null, new(34.2, 38.9));
        address = await NameAsync(new(34.2, 38.9));
        Assert.Equal(("استراحة", true), (address.Name, address.Complete));
    }

    private async Task<PlacesFound> FindAsync(string text, GeoPoint? near = null, Language language = Language.Arabic)
    {
        await using var scope = _host.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<PlaceSearch>().FindAsync(text, near, language, TestContext.Current.CancellationToken);
    }

    private async Task<AddressFound> NameAsync(GeoPoint point, Language language = Language.Arabic)
    {
        await using var scope = _host.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<PlaceSearch>().NameAsync(point, language, TestContext.Current.CancellationToken);
    }

    /// <summary>The places table without a database.</summary>
    private sealed class PlayedTable : IPlaceMemory
    {
        private readonly List<KnownPlace> _places = [];

        public void Add(string arabic, string? english, GeoPoint point) => _places.Add(new(new()
        {
            Id = Guid.NewGuid(),
            NameArabic = arabic,
            NameEnglish = english,
            Point = point,
        }));

        public void Clear() => _places.Clear();

        public ValueTask<IReadOnlyList<KnownPlace>> GetAsync(CancellationToken cancellationToken) => new(_places);

        public void Forget()
        {
        }
    }

    /// <summary>The two settings of the search, as the test wants them.</summary>
    private sealed class PlayedLimit : ISettings
    {
        public int Results { get; set; } = 10;

        public int Letters { get; set; } = 2;

        public ValueTask<T> GetAsync<T>(Setting<T> setting, SettingScope scope, CancellationToken cancellationToken) => new(setting.Key switch
        {
            "cfg.maps.search_results" => (T)(object)Results,
            "cfg.maps.search_min_chars" => (T)(object)Letters,
            _ => setting.Default,
        });
    }
}
