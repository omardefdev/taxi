using System.Text.Json;
using System.Text.Json.Nodes;
using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.Identity;

/// <summary>The saved addresses of a rider (F-03.2, PLAN-23 sections 3.1 to 3.6): AC-23-c, AC-23-d, AC-23-e, AC-23-f and AC-23-g.</summary>
public sealed class SavedAddressTests(IdentityServer server, PostgresServer postgres) : IClassFixture<IdentityServer>
{
    private const string Path = "/rider/saved-addresses";
    private const string Setting = "cfg.maps.saved_addresses_max";
    private const string Limit = "409 identity.address_limit_reached";
    private const string Taken = "409 identity.address_type_taken";
    private const string NotFound = "404 common.not_found";
    private const string Unfinished = "403 identity.consent_required";

    /// <summary>An invented place, some way out in the desert.</summary>
    private static readonly JsonObject Somewhere = Point(33.812345, 38.654321);

    [Fact]
    public async Task An_address_of_each_type_is_kept_and_stands_in_its_order()
    {
        var rider = await server.Rider().EnterAsync();
        Assert.Equal("""{"items":[]}""", (await rider.AskAsync(Path)).Text);

        var expected = new Dictionary<string, string>();
        foreach (var (type, description) in new[] { ("Other", "بيت أهلي"), ("Work", "المكتب"), ("Other", "Gym"), ("Home", "البيت") })
        {
            server.Clock.Advance(TimeSpan.FromSeconds(1));
            var id = Guid.NewGuid();
            var answer = await rider.PostAsync(Path, new { id, type, place = Somewhere, description });
            Assert.Equal("200", AppUser.Short(answer));
            var now = JsonSerializer.Serialize(server.Clock.GetUtcNow().UtcDateTime);
            Assert.True(JsonNode.DeepEquals(
                JsonNode.Parse(
                    $$"""
                    {"id":"{{id}}","type":"{{type}}","place":{"lat":33.812345,"lng":38.654321},"description":"{{description}}","createdAt":{{now}},"changedAt":{{now}}}
                    """),
                JsonNode.Parse(answer.Text)), answer.Text);
            expected.Add(description, answer.Text);
        }

        // The home, the work, then the others, the newest first.
        Assert.Equal(
            $$"""{"items":[{{string.Join(',', ((string[])["البيت", "المكتب", "Gym", "بيت أهلي"]).Select(name => expected[name]))}}]}""",
            (await rider.AskAsync(Path)).Text);
    }

    [Fact]
    public async Task Each_part_of_an_address_changes_alone_and_with_the_others()
    {
        var rider = await server.Rider().EnterAsync();
        var id = await SaveAsync(rider, "Other", "أول");
        var other = await SaveAsync(rider, "Other", "ثانٍ");
        var untouched = await RowAsync(rider, other);

        await ChangeAsync(new { type = "Work" }, "Work 33.812345 38.654321 أول");
        await ChangeAsync(new { place = Point(34.1, 37.2) }, "Work 34.1 37.2 أول");
        await ChangeAsync(new { description = "  آخر  " }, "Work 34.1 37.2 آخر");
        await ChangeAsync(new { description = "" }, "Work 34.1 37.2 ");
        await ChangeAsync(new { type = "Home", place = Point(35.5, 36.5), description = "كل شيء" }, "Home 35.5 36.5 كل شيء");
        // Nothing given, or what stands there already, changes nothing: also not the moment of the change.
        await ChangeAsync(new { }, "Home 35.5 36.5 كل شيء", isNew: false);
        await ChangeAsync(new { type = "Home", place = Point(35.5, 36.5), description = "كل شيء" }, "Home 35.5 36.5 كل شيء", isNew: false);
        await ChangeAsync(new { type = (string?)null, place = (object?)null, description = (string?)null }, "Home 35.5 36.5 كل شيء", isNew: false);

        Assert.Equal(untouched, await RowAsync(rider, other));

        async Task ChangeAsync(object change, string expected, bool isNew = true)
        {
            var before = await RowAsync(rider, id);
            server.Clock.Advance(TimeSpan.FromMinutes(1));
            var answer = await rider.PatchAsync($"{Path}/{id}", change);

            Assert.Equal("200", AppUser.Short(answer));
            Assert.Equal(expected, Shown(answer.Json));
            Assert.Equal(answer.Text, await RowAsync(rider, id));
            Assert.Equal(isNew, before != answer.Text);
            Assert.Equal(id, answer.Json.GetProperty("id").GetGuid());
            Assert.Equal(JsonDocument.Parse(before).RootElement.GetProperty("createdAt").GetString(), answer.Member("createdAt"));
        }
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData("  بيت أهلي  ", "بيت أهلي")]
    [InlineData("turn\u202Earound", "turnaround")]
    [InlineData("<b>\"Home\" & 'co'</b>", "<b>\"Home\" & 'co'</b>")]
    [InlineData("شقة 3\nالطابق", null)]
    [InlineData("tab\there", null)]
    [InlineData("nothing\u0000", null)]
    [InlineData("bell\u0007", null)]
    public async Task A_description_is_one_line_of_plain_text(string typed, string? kept)
    {
        var rider = await server.Rider().EnterAsync();
        var id = await SaveAsync(rider, "Other", "before");

        var saved = await rider.PostAsync(Path, new { id = Guid.NewGuid(), type = "Other", place = Somewhere, description = typed });
        var changed = await rider.PatchAsync($"{Path}/{id}", new { description = typed });

        foreach (var answer in (Answer[])[saved, changed])
        {
            if (kept is null)
            {
                Assert.Equal(["description: malformed"], answer.FieldErrors());
            }
            else
            {
                Assert.Equal(("200", kept), (AppUser.Short(answer), answer.Member("description")));
            }
        }

        Assert.Equal(kept is null ? ["before"] : [kept, kept], await DescriptionsAsync(rider));
    }

    [Fact]
    public async Task A_description_has_a_hundred_characters_at_most_and_may_be_left_out()
    {
        var rider = await server.Rider().EnterAsync();
        var longest = new string('ب', 100);

        var id = await SaveAsync(rider, "Other", $"  {longest} ");
        Assert.Equal(["description: out_of_range"], (await rider.PatchAsync($"{Path}/{id}", new { description = longest + "ب" })).FieldErrors());
        Assert.Equal(
            ["description: out_of_range"],
            (await rider.PostAsync(Path, new { id = Guid.NewGuid(), type = "Other", place = Somewhere, description = longest + "ب" })).FieldErrors());
        Assert.Equal([longest], await DescriptionsAsync(rider));

        server.Clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal("", (await rider.PostAsync(Path, new { id = Guid.NewGuid(), type = "Other", place = Somewhere })).Member("description"));
        Assert.Equal(["", longest], await DescriptionsAsync(rider));
    }

    [Theory]
    [InlineData(90, 180)]
    [InlineData(-90, -180)]
    [InlineData(0, 0)]
    [InlineData(-0.000001, 0.000001)]
    public async Task Every_point_of_the_earth_is_taken(double lat, double lng)
    {
        var rider = await server.Rider().EnterAsync();

        var saved = await rider.PostAsync(Path, new { id = Guid.NewGuid(), type = "Other", place = Point(lat, lng) });

        Assert.Equal((lat, lng), PlaceOf(saved.Json));
        Assert.Equal(saved.Text, await RowAsync(rider, saved.Json.GetProperty("id").GetGuid()));
    }

    [Theory]
    [InlineData("""{"type":"Other","place":{"lat":33,"lng":36}}""", "body: malformed")]
    [InlineData("""{"id":"00000000-0000-0000-0000-000000000000","type":"Other","place":{"lat":33,"lng":36}}""", "id: required")]
    [InlineData("""{"id":"no","type":"Other","place":{"lat":33,"lng":36}}""", "id: malformed")]
    [InlineData("""{"id":"4d9ae5a2-95cc-4bd1-a5b8-3fd1fbbfa1a5","place":{"lat":33,"lng":36}}""", "body: malformed")]
    [InlineData("""{"id":"4d9ae5a2-95cc-4bd1-a5b8-3fd1fbbfa1a5","type":"School","place":{"lat":33,"lng":36}}""", "type: malformed")]
    [InlineData("""{"id":"4d9ae5a2-95cc-4bd1-a5b8-3fd1fbbfa1a5","type":0,"place":{"lat":33,"lng":36}}""", "type: malformed")]
    [InlineData("""{"id":"4d9ae5a2-95cc-4bd1-a5b8-3fd1fbbfa1a5","type":"Other"}""", "body: malformed")]
    [InlineData("""{"id":"4d9ae5a2-95cc-4bd1-a5b8-3fd1fbbfa1a5","type":"Other","place":null}""", "place: required")]
    [InlineData("""{"id":"4d9ae5a2-95cc-4bd1-a5b8-3fd1fbbfa1a5","type":"Other","place":{"lat":90.000001,"lng":36}}""", "place: malformed")]
    [InlineData("""{"id":"4d9ae5a2-95cc-4bd1-a5b8-3fd1fbbfa1a5","type":"Other","place":{"lat":33,"lng":-180.000001}}""", "place: malformed")]
    [InlineData("""{"id":"4d9ae5a2-95cc-4bd1-a5b8-3fd1fbbfa1a5","type":"Other","place":{"lat":33}}""", "place: malformed")]
    public async Task What_is_no_address_is_refused_and_nothing_is_kept(string body, string error)
    {
        var rider = await server.Rider().EnterAsync();

        var refused = await rider.PostTextAsync(Path, body);

        Assert.Equal("400 common.validation_failed", AppUser.Short(refused));
        Assert.Equal([error], refused.FieldErrors());
        Assert.Empty(await DescriptionsAsync(rider));
    }

    [Theory]
    [InlineData("""{"type":"School"}""", "type: malformed")]
    [InlineData("""{"place":{"lat":-91,"lng":36}}""", "place: malformed")]
    [InlineData("""{"description":7}""", "description: malformed")]
    public async Task A_change_to_what_is_no_address_is_refused(string body, string error)
    {
        var rider = await server.Rider().EnterAsync();
        var id = await SaveAsync(rider, "Home", "البيت");
        var before = await RowAsync(rider, id);
        server.Clock.Advance(TimeSpan.FromSeconds(1));

        var refused = await rider.PatchAsync($"{Path}/{id}", JsonNode.Parse(body)!);

        Assert.Equal([error], refused.FieldErrors());
        Assert.Equal(before, await RowAsync(rider, id));
    }

    [Fact]
    public async Task A_rider_has_one_home_and_one_work_and_any_number_of_others()
    {
        var rider = await server.Rider().EnterAsync();
        var home = await SaveAsync(rider, "Home", "البيت");
        var work = await SaveAsync(rider, "Work", "العمل");
        var other = await SaveAsync(rider, "Other", "أول");
        await SaveAsync(rider, "Other", "ثانٍ");
        var before = (await rider.AskAsync(Path)).Text;

        foreach (var type in (string[])["Home", "Work"])
        {
            Assert.Equal(Taken, AppUser.Short(await rider.PostAsync(Path, new { id = Guid.NewGuid(), type, place = Somewhere })));
            Assert.Equal(Taken, AppUser.Short(await rider.PatchAsync($"{Path}/{other}", new { type, description = "لا" })));
        }

        Assert.Equal(Taken, AppUser.Short(await rider.PatchAsync($"{Path}/{home}", new { type = "Work" })));
        Assert.Equal(before, (await rider.AskAsync(Path)).Text);

        // The home moves: one home remains, with its identifier (F-03/AC-7).
        var moved = await rider.PatchAsync($"{Path}/{home}", new { type = "Home", place = Point(34.5, 37.5), description = "بيت جديد" });
        Assert.Equal((home, "Home 34.5 37.5 بيت جديد"), (moved.Json.GetProperty("id").GetGuid(), Shown(moved.Json)));
        Assert.Equal(["Home", "Work", "Other", "Other"], await TypesAsync(rider));

        // The type is free again when its address has another one, or is gone.
        Assert.Equal("200", AppUser.Short(await rider.PatchAsync($"{Path}/{home}", new { type = "Other" })));
        Assert.Equal("200", AppUser.Short(await rider.PatchAsync($"{Path}/{other}", new { type = "Home" })));
        Assert.Equal("204", AppUser.Short(await rider.DeleteAsync($"{Path}/{work}")));
        await SaveAsync(rider, "Work", "عمل جديد");
        Assert.Equal(["Home", "Work", "Other", "Other"], await TypesAsync(rider));
    }

    [Fact]
    public async Task The_limit_is_twenty_and_a_change_counts_for_the_next_request()
    {
        await using var own = new IdentityServer(postgres);
        await own.InitializeAsync();
        var rider = await own.Rider().EnterAsync();
        var first = await SaveAsync(rider, "Home", "0");
        for (var number = 1; number < 20; number++)
        {
            await SaveAsync(rider, "Other", $"{number}");
        }

        // One more is refused, and the refusal names the limit in the language of the rider.
        await RefuseAsync("الحد الأعلى للعناوين المحفوظة هو 20.");
        rider.Language = "en";
        await RefuseAsync("The limit of saved addresses is 20.");
        // The one that is there already is no new one, and a change needs no place.
        Assert.Equal("200", AppUser.Short(await rider.PostAsync(Path, new { id = first, type = "Home", place = Somewhere })));
        Assert.Equal("200", AppUser.Short(await rider.PatchAsync($"{Path}/{first}", new { description = "changed" })));
        // A second home at the limit: another place would not help, so the type is what the answer says.
        Assert.Equal(Taken, AppUser.Short(await rider.PostAsync(Path, new { id = Guid.NewGuid(), type = "Home", place = Somewhere })));

        await own.Host.SetAsync(Setting, "21");
        await SaveAsync(rider, "Other", "21");
        await RefuseAsync("The limit of saved addresses is 21.");

        // A lower value removes nothing. Nobody above it adds one until there are fewer.
        await own.Host.SetAsync(Setting, "19");
        Assert.Equal(21, (await TypesAsync(rider)).Count);
        for (var left = 21; left > 18; left--)
        {
            await RefuseAsync("The limit of saved addresses is 19.");
            var last = (await rider.AskAsync(Path)).Json.GetProperty("items").EnumerateArray().Last().GetProperty("id").GetGuid();
            Assert.Equal("204", AppUser.Short(await rider.DeleteAsync($"{Path}/{last}")));
        }

        await SaveAsync(rider, "Other", "19");
        await RefuseAsync("The limit of saved addresses is 19.");
        Assert.Equal(19, (await TypesAsync(rider)).Count);

        async Task RefuseAsync(string words)
        {
            var refused = await rider.PostAsync(Path, new { id = Guid.NewGuid(), type = "Other", place = Somewhere });
            Assert.Equal(Limit, AppUser.Short(refused));
            Assert.StartsWith(words, refused.Member("detail"), StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Only_the_owner_reaches_an_address()
    {
        var (owner, stranger) = (await server.Rider().EnterAsync(), await server.Rider().EnterAsync());
        var id = await SaveAsync(owner, "Home", "البيت");
        var before = await RowAsync(owner, id);

        // Exactly as an identifier that does not exist.
        foreach (var asked in (Guid[])[id, Guid.NewGuid()])
        {
            Assert.Equal(NotFound, AppUser.Short(await stranger.PatchAsync($"{Path}/{asked}", new { description = "x" })));
            Assert.Equal(NotFound, AppUser.Short(await stranger.DeleteAsync($"{Path}/{asked}")));
        }

        Assert.Equal(NotFound, AppUser.Short(await owner.DeleteAsync($"{Path}/no-identifier")));
        Assert.Empty(await TypesAsync(stranger));
        Assert.Equal(before, await RowAsync(owner, id));
    }

    [Fact]
    public async Task Only_a_rider_with_an_active_account_has_these_paths()
    {
        var registering = server.Rider();
        await registering.SignInAsync();
        var driver = await (await server.DriverAsync()).EnterAsync();
        var blocked = await server.Rider().EnterAsync();
        await server.BlockAsync(blocked);

        await RefuseAsync(registering, Unfinished);
        await RefuseAsync(driver, NotFound);
        await RefuseAsync(server.Rider(), "401 identity.session_expired");
        await RefuseAsync(blocked, AppUser.Short(await blocked.AskAsync("/rider/profile")));
        Assert.NotEqual("200", await blocked.TryAsync(Path));

        static async Task RefuseAsync(AppUser user, string expected)
        {
            var answers = new List<Answer>
            {
                await user.AskAsync(Path),
                await user.PostAsync(Path, new { id = Guid.NewGuid(), type = "Home", place = Somewhere }),
                await user.PatchAsync($"{Path}/{Guid.NewGuid()}", new { description = "x" }),
                await user.DeleteAsync($"{Path}/{Guid.NewGuid()}"),
            };
            Assert.Equal([expected, expected, expected, expected], answers.Select(AppUser.Short));
        }
    }

    [Fact]
    public async Task The_same_request_a_second_time_changes_nothing()
    {
        var rider = await server.Rider().EnterAsync();
        var id = Guid.NewGuid();
        var body = new { id, type = "Home", place = Somewhere, description = "البيت" };

        var first = await rider.PostAsync(Path, body);
        server.Clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(("200", first.Text), await AnswerOfAsync(rider.PostAsync(Path, body)));
        // What stands there answers, also to a request that says something else.
        Assert.Equal(("200", first.Text), await AnswerOfAsync(rider.PostAsync(Path, new { id, type = "Work", place = Point(1, 1), description = "x" })));

        var change = new { type = "Work", description = "العمل" };
        var changed = await rider.PatchAsync($"{Path}/{id}", change);
        server.Clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(("200", changed.Text), await AnswerOfAsync(rider.PatchAsync($"{Path}/{id}", change)));
        Assert.Equal(("200", changed.Text), await AnswerOfAsync(rider.PostAsync(Path, body)));
        Assert.Equal(["Work"], await TypesAsync(rider));

        Assert.Equal("204", AppUser.Short(await rider.DeleteAsync($"{Path}/{id}")));
        Assert.Equal(NotFound, AppUser.Short(await rider.DeleteAsync($"{Path}/{id}")));
        Assert.Equal(NotFound, AppUser.Short(await rider.PatchAsync($"{Path}/{id}", change)));
        Assert.Empty(await TypesAsync(rider));

        static async Task<(string, string)> AnswerOfAsync(Task<Answer> asked) => (AppUser.Short(await asked), (await asked).Text);
    }

    [Fact]
    public async Task Two_riders_may_have_the_same_identifier()
    {
        var (first, second) = (await server.Rider().EnterAsync(), await server.Rider().EnterAsync());
        var id = await SaveAsync(first, "Home", "للأول");
        Assert.Equal("200", AppUser.Short(await second.PostAsync(Path, new { id, type = "Home", place = Point(35, 37), description = "للثاني" })));

        Assert.Equal("200", AppUser.Short(await second.PatchAsync($"{Path}/{id}", new { type = "Work" })));
        Assert.Equal(("Home 33.812345 38.654321 للأول", "Work 35 37 للثاني"), (await ShownAsync(first), await ShownAsync(second)));

        Assert.Equal("204", AppUser.Short(await first.DeleteAsync($"{Path}/{id}")));
        Assert.Empty(await TypesAsync(first));
        Assert.Equal("Work 35 37 للثاني", await ShownAsync(second));

        async Task<string> ShownAsync(AppUser rider) => Shown(JsonDocument.Parse(await RowAsync(rider, id)).RootElement);
    }

    private static JsonObject Point(double lat, double lng) => new() { ["lat"] = lat, ["lng"] = lng };

    private static (double Lat, double Lng) PlaceOf(JsonElement address) =>
        (address.GetProperty("place").GetProperty("lat").GetDouble(), address.GetProperty("place").GetProperty("lng").GetDouble());

    private static string Shown(JsonElement address) => FormattableString.Invariant(
        $"{address.GetProperty("type").GetString()} {PlaceOf(address).Lat} {PlaceOf(address).Lng} {address.GetProperty("description").GetString()}");

    private static async Task<Guid> SaveAsync(AppUser rider, string type, string description)
    {
        var id = Guid.NewGuid();
        Assert.Equal("200", AppUser.Short(await rider.PostAsync(Path, new { id, type, place = Somewhere, description })));
        return id;
    }

    private static async Task<List<JsonElement>> ItemsAsync(AppUser rider) =>
        [.. (await rider.AskAsync(Path)).Json.GetProperty("items").EnumerateArray()];

    /// <summary>One address, as the list has it.</summary>
    private static async Task<string> RowAsync(AppUser rider, Guid id) =>
        Assert.Single(await ItemsAsync(rider), item => item.GetProperty("id").GetGuid() == id).GetRawText();

    private static async Task<List<string?>> TypesAsync(AppUser rider) =>
        [.. (await ItemsAsync(rider)).Select(item => item.GetProperty("type").GetString())];

    private static async Task<List<string?>> DescriptionsAsync(AppUser rider) =>
        [.. (await ItemsAsync(rider)).Select(item => item.GetProperty("description").GetString())];
}
