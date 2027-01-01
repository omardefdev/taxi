using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>AC-16-g: what each party of a trip reads in each state, and that nobody else finds it (PLAN-16 section 3.7).</summary>
public sealed class TripReadingTests(IdentityServer server) : IClassFixture<IdentityServer>, IAsyncLifetime
{
    /// <summary>Every answer has these.</summary>
    private const string Always = "id number state sequence moments pickup dropoff plannedRoute serviceType estimatedFare paymentMethod";

    private TripHost _host = null!;

    public async ValueTask InitializeAsync() => _host = await StartAsync(server);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Theory]
    [InlineData(TripState.Accepted, "vehicle driver code", "vehicle rider", "requestedAt searchingAt acceptedAt")]
    [InlineData(TripState.Arrived, "vehicle driver code", "vehicle rider noShow codeEntry", "requestedAt searchingAt acceptedAt arrivedAt")]
    [InlineData(TripState.InProgress, "vehicle driver", "vehicle rider", "requestedAt searchingAt acceptedAt arrivedAt startedAt")]
    [InlineData(
        TripState.AwaitingPayment, "vehicle driver finalFare", "vehicle rider finalFare",
        "requestedAt searchingAt acceptedAt arrivedAt startedAt endedAt")]
    [InlineData(
        TripState.Completed, "vehicle driver finalFare collectedCash invoiceNumber ratingOpenUntil", "vehicle rider finalFare collectedCash invoiceNumber",
        "requestedAt searchingAt acceptedAt arrivedAt startedAt endedAt completedAt")]
    public async Task Each_party_reads_what_the_table_gives_it(TripState state, string rider, string driver, string moments)
    {
        var (person, chauffeur) = (await _host.RiderAsync(), await _host.DriverAsync());
        var id = await _host.SearchAsync(person);
        await _host.MoveAsync(id, state, await _host.AccountOfAsync(chauffeur));

        await AssertReadsAsync(person, id, state, rider, moments);
        await AssertReadsAsync(chauffeur, id, state, driver, moments);
    }

    [Theory]
    [InlineData(TripState.Searching, "", "requestedAt searchingAt")]
    [InlineData(TripState.NoDriverFound, "", "requestedAt searchingAt noDriverFoundAt")]
    [InlineData(TripState.Cancelled, "cancellation", "requestedAt searchingAt cancelledAt")]
    public async Task A_trip_without_a_driver_has_its_rider_alone(TripState state, string rider, string moments)
    {
        var (person, chauffeur) = (await _host.RiderAsync(), await _host.DriverAsync());
        var id = await _host.SearchAsync(person);
        await _host.MoveAsync(id, state, Guid.Empty);

        await AssertReadsAsync(person, id, state, rider, moments);
        Assert.Equal("404 common.not_found", await chauffeur.TryAsync($"{Address}/{id}"));
    }

    [Fact]
    public async Task A_driver_who_held_a_cancelled_trip_still_reads_it_with_its_vehicle()
    {
        var (person, chauffeur) = (await _host.RiderAsync(), await _host.DriverAsync());
        var id = await _host.SearchAsync(person);
        await _host.MoveAsync(id, TripState.Accepted, await _host.AccountOfAsync(chauffeur));
        await _host.MoveAsync(id, TripState.Cancelled, Guid.Empty);

        await AssertReadsAsync(person, id, TripState.Cancelled, "cancellation", "requestedAt searchingAt acceptedAt cancelledAt");
        await AssertReadsAsync(chauffeur, id, TripState.Cancelled, "cancellation vehicle rider", "requestedAt searchingAt acceptedAt cancelledAt");
    }

    [Fact]
    public async Task The_values_are_those_of_the_trip_in_the_language_of_the_request()
    {
        var (person, chauffeur) = (await _host.RiderAsync(), await _host.DriverAsync());
        var id = await _host.SearchAsync(person);
        await _host.MoveAsync(id, TripState.Completed, await _host.AccountOfAsync(chauffeur));
        chauffeur.Language = "en";

        var (arabic, english) = (await person.AskAsync($"{Address}/{id}"), await chauffeur.AskAsync($"{Address}/{id}"));

        Assert.Equal(("اقتصادي", "Economy"), (Text(arabic, "serviceType", "name"), Text(english, "serviceType", "name")));
        Assert.Equal((_host.Type.ToString(), "4"), (Text(arabic, "serviceType", "id"), Text(arabic, "serviceType", "capacity")));
        Assert.Equal(
            """{"plate":"123456","typeName":"Kia Rio","colour":"White","colourName":"White","mark":"خط أصفر"}""", Text(english, "vehicle"));
        Assert.Equal(
            ("""{"lat":33.05,"lng":36.05}""", """{"lat":33.25,"lng":36.05}""", """{"amount":"380.00","currency":"SYP"}"""),
            (Text(arabic, "pickup"), Text(arabic, "dropoff"), Text(arabic, "estimatedFare")));
        Assert.Equal(("10000", "960"), (Text(arabic, "plannedRoute", "distanceMetres"), Text(arabic, "plannedRoute", "durationSeconds")));
        Assert.StartsWith("uxi|~@", Text(arabic, "plannedRoute", "line"), StringComparison.Ordinal);
        Assert.Equal(
            "380.00 100.00 200.00 80.00 0.00 0.00",
            string.Join(' ', "total flagFall distance time minimum rounding".Split(' ').Select(part => Text(arabic, "finalFare", part, "amount"))));
        Assert.Equal(("10000", "0", "Matched"), (Text(arabic, "finalFare", "distanceMetres"), Text(arabic, "finalFare", "durationSeconds"), Text(arabic, "finalFare", "distanceMethod")));
        Assert.Equal(("380.00", "0.00"), (Text(arabic, "collectedCash", "received", "amount"), Text(arabic, "collectedCash", "uncollected", "amount")));
    }

    /// <summary>
    /// F-10/AC-3 and F-10/BR-3: the first name alone, and a phone number only while the driver holds the trip (PLAN-25
    /// section 3.1). In which answers it stands is in <see cref="PartyNumberTests"/>.
    /// </summary>
    [Fact]
    public async Task Each_party_reads_the_first_name_of_the_other_one_and_the_number_only_while_the_driver_holds_the_trip()
    {
        var (person, chauffeur) = (await _host.RiderAsync(), await _host.DriverAsync());
        var driver = await _host.AccountOfAsync(chauffeur);
        await _host.QueryAsync<int>($"UPDATE identity.drivers SET name = 'عبد الرحمن الحمصي' WHERE id = '{driver}' RETURNING 1");
        var id = await _host.SearchAsync(person);
        // Through the dispatch, which asks for the name.
        Assert.Equal(AcceptOutcome.Done, await _host.AcceptAsync(id, driver, await _host.AddVehicleAsync()));
        var texts = new List<string>();
        foreach (var state in (TripState[])[TripState.Accepted, TripState.Arrived, TripState.InProgress, TripState.AwaitingPayment, TripState.Completed])
        {
            await _host.MoveAsync(id, state, driver);
            var (rider, holder) = (await person.AskAsync($"{Address}/{id}"), await chauffeur.AskAsync($"{Address}/{id}"));
            var (ofDriver, ofRider) = state == TripState.Completed ? ("null", "null") : ($"\"{chauffeur.Phone}\"", $"\"{person.Phone}\"");
            Assert.Equal($$"""{"firstName":"عبد الرحمن","averageRating":null,"phone":{{ofDriver}}}""", Unescaped(rider, "driver"));
            Assert.Equal($$"""{"firstName":"ليلى","phone":{{ofRider}}}""", Unescaped(holder, "rider"));
            texts.AddRange([rider.Text, holder.Text, (await person.AskAsync($"{Address}/current")).Text, (await chauffeur.AskAsync($"{Address}/current")).Text]);
        }

        // A driver has the name in the trip as it was at the acceptance. A rider has the one of the account.
        await _host.QueryAsync<int>($"UPDATE identity.drivers SET name = 'سامر الحمصي' WHERE id = '{driver}' RETURNING 1");
        await _host.QueryAsync<int>($"UPDATE identity.riders SET name = 'أم خالد الحلبي' WHERE id = '{await _host.AccountOfAsync(person)}' RETURNING 1");
        var (after, later) = (await person.AskAsync($"{Address}/{id}"), await chauffeur.AskAsync($"{Address}/{id}"));
        Assert.Equal(("عبد الرحمن", "أم خالد"), (Text(after, "driver", "firstName"), Text(later, "rider", "firstName")));
        texts.AddRange([after.Text, later.Text]);

        Assert.All(
            (string[])["الحمصي", "الحلبي", "حداد", (await _host.AccountOfAsync(person)).ToString(), driver.ToString()],
            part => Assert.DoesNotContain(texts, text => Regex.Unescape(text).Contains(part, StringComparison.Ordinal)));
    }

    [Fact]
    public async Task A_trip_that_came_back_has_the_name_and_the_vehicle_of_its_next_driver()
    {
        var person = await _host.RiderAsync();
        var (first, second) = (await _host.AccountOfAsync(await _host.DriverAsync()), await _host.AccountOfAsync(await _host.DriverAsync()));
        await _host.QueryAsync<int>($"UPDATE identity.drivers SET name = 'نور' WHERE id = '{second}' RETURNING 1");
        var vehicle = await _host.AddVehicleAsync();
        var id = await _host.SearchAsync(person);
        await _host.AcceptAsync(id, first, vehicle);
        Assert.Equal("سامر", Text(await person.AskAsync($"{Address}/{id}"), "driver", "firstName"));

        await _host.GiveBackAsync(id, first);
        await AssertReadsAsync(person, id, TripState.Searching, "", "requestedAt searchingAt");
        await _host.AcceptAsync(id, second, vehicle);

        Assert.Equal("نور", Text(await person.AskAsync($"{Address}/{id}"), "driver", "firstName"));
    }

    /// <summary>
    /// A rider app tells a search that began after a driver gave the trip back from the first one by these
    /// two moments alone (PLAN-24 section 3.16).
    /// </summary>
    [Fact]
    public async Task The_first_search_begins_at_the_request_and_one_after_a_driver_gave_the_trip_back_begins_later()
    {
        var (person, driver) = (await _host.RiderAsync(), await _host.AccountOfAsync(await _host.DriverAsync()));
        var id = await _host.SearchAsync(person);
        var requested = _host.Clock.GetUtcNow();
        Assert.Equal((requested, requested), await ReadMomentsAsync());

        _host.Clock.Advance(TimeSpan.FromSeconds(7));
        Assert.Equal(AcceptOutcome.Done, await _host.AcceptAsync(id, driver, await _host.AddVehicleAsync()));
        Assert.Equal((requested, requested), await ReadMomentsAsync());

        _host.Clock.Advance(TimeSpan.FromSeconds(5));
        await _host.GiveBackAsync(id, driver);
        Assert.Equal((requested, requested.AddSeconds(12)), await ReadMomentsAsync());

        async Task<(DateTimeOffset Requested, DateTimeOffset Searching)> ReadMomentsAsync()
        {
            var moments = (await person.AskAsync($"{Address}/{id}")).Json.GetProperty("moments");
            return (moments.GetProperty("requestedAt").GetDateTimeOffset(), moments.GetProperty("searchingAt").GetDateTimeOffset());
        }
    }

    /// <summary>A driver whom nobody knows takes the trip all the same.</summary>
    [Fact]
    public async Task A_name_that_nobody_knows_is_null_and_holds_up_nothing()
    {
        var (person, id) = (await _host.RiderAsync(), Guid.Empty);
        id = await _host.SearchAsync(person);

        Assert.Equal(AcceptOutcome.Done, await _host.AcceptAsync(id, Guid.NewGuid(), await _host.AddVehicleAsync()));

        Assert.Equal("""{"firstName":null,"averageRating":null,"phone":null}""", Text(await person.AskAsync($"{Address}/{id}"), "driver"));
    }

    /// <summary>The path of one trip, the list of the open ones and the answer to a step say the same.</summary>
    [Fact]
    public async Task Every_answer_with_a_trip_has_the_same_members()
    {
        var (person, chauffeur) = (await _host.RiderAsync(), await _host.DriverAsync());
        var id = await _host.SearchAsync(person);
        await _host.MoveAsync(id, TripState.Accepted, await _host.AccountOfAsync(chauffeur));
        await AssertSameAsync(person, null);
        await _host.SendPlaceAsync(chauffeur, FromPickup(10));

        await AssertSameAsync(chauffeur, await StepAsync(chauffeur, id, "arrive"));
        await AssertSameAsync(chauffeur, await StepAsync(chauffeur, id, "start", new { code = await _host.CodeOfAsync(id) }));
        var ended = await StepAsync(chauffeur, id, "end");
        await AssertSameAsync(chauffeur, ended);
        await AssertSameAsync(person, null);
        var fare = Text(ended, "finalFare", "total", "amount");
        var paid = await chauffeur.PostOnceAsync(
            $"{Address}/{id}/cash-payment", Guid.NewGuid(), new { received = new { amount = fare, currency = "SYP" } });
        Assert.Equal((await chauffeur.AskAsync($"{Address}/{id}")).Text, paid.Text);

        async Task AssertSameAsync(AppUser reader, Answer? step)
        {
            var one = await reader.AskAsync($"{Address}/{id}");
            Assert.Equal($$"""{"items":[{{one.Text}}]}""", (await reader.AskAsync($"{Address}/current")).Text);
            Assert.Equal(one.Text, step?.Text ?? one.Text);
        }
    }

    [Fact]
    public async Task A_cancellation_says_who_and_why_and_never_its_text()
    {
        var person = await _host.RiderAsync();
        var id = await _host.SearchAsync(person);
        await TripRows.TakeAsync(_host.Host, id, new Modules.Trips.Domain.CancelAct
        {
            Actor = TripActor.Staff(Guid.NewGuid()),
            At = _host.Clock.GetUtcNow(),
            Reason = CancellationReason.AdminOther,
            Text = "نص لا يخرج",
        });

        var answer = await person.AskAsync($"{Address}/{id}");

        Assert.Equal("""{"cancelledBy":"Staff","reason":"admin_other"}""", Text(answer, "cancellation"));
        Assert.DoesNotContain("نص لا يخرج", answer.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Nobody_else_finds_a_trip()
    {
        var chauffeur = await _host.DriverAsync();
        var id = await _host.SearchAsync(await _host.RiderAsync());
        await _host.MoveAsync(id, TripState.Accepted, await _host.AccountOfAsync(chauffeur));

        foreach (var stranger in new[] { await _host.RiderAsync(), await _host.DriverAsync() })
        {
            Assert.Equal("404 common.not_found", await stranger.TryAsync($"{Address}/{id}"));
            Assert.Equal("404 common.not_found", await stranger.TryAsync($"{Address}/{Guid.NewGuid()}"));
            Assert.Equal("404 common.not_found", await stranger.TryAsync($"{Address}/1"));
            Assert.Equal("""{"items":[]}""", (await stranger.AskAsync($"{Address}/current")).Text);
        }

        Assert.Equal("401 identity.session_expired", await _host.Catalog.Stranger().TryAsync($"{Address}/{id}"));
        Assert.Equal("401 identity.session_expired", await _host.Catalog.Stranger().TryAsync($"{Address}/current"));
    }

    [Fact]
    public async Task The_open_trips_of_a_rider_come_newest_first_and_a_driver_gets_the_one_he_holds()
    {
        await _host.SetAsync("cfg.trip.max_active_per_rider", "2");
        var (person, chauffeur) = (await _host.RiderAsync(), await _host.DriverAsync());
        Assert.Empty(await CurrentAsync(person));
        var first = await _host.SearchAsync(person);
        Assert.Equal([first], await CurrentAsync(person));
        _host.Clock.Advance(TimeSpan.FromSeconds(1));
        var second = await _host.SearchAsync(person);
        Assert.Equal([second, first], await CurrentAsync(person));

        var driver = await _host.AccountOfAsync(chauffeur);
        await _host.MoveAsync(first, TripState.AwaitingPayment, driver);
        Assert.Equal([second, first], await CurrentAsync(person));
        Assert.Equal([first], await CurrentAsync(chauffeur));
        await _host.MoveAsync(first, TripState.Completed, driver);
        Assert.Equal([second], await CurrentAsync(person));
        Assert.Empty(await CurrentAsync(chauffeur));
    }

    private static async Task<IEnumerable<Guid>> CurrentAsync(AppUser reader)
    {
        var answer = await reader.AskAsync($"{Address}/current");
        Assert.Equal(HttpStatusCode.OK, answer.Status);
        return answer.Json.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid());
    }

    /// <summary>The members with a value, and no other one.</summary>
    private static async Task AssertReadsAsync(AppUser reader, Guid id, TripState state, string more, string moments)
    {
        var answer = await reader.AskAsync($"{Address}/{id}");

        Assert.Equal((HttpStatusCode.OK, state.ToString()), (answer.Status, answer.Member("state")));
        Assert.Equal(Names(string.Join(' ', Always, more)), Known(answer.Json));
        Assert.Equal(Names(moments), Known(answer.Json.GetProperty("moments")));
    }

    private static IEnumerable<string> Names(string list) =>
        list.Split(' ', StringSplitOptions.RemoveEmptyEntries).Order(StringComparer.Ordinal);

    private static IEnumerable<string> Known(JsonElement members) =>
        members.EnumerateObject().Where(member => member.Value.ValueKind != JsonValueKind.Null).Select(member => member.Name).Order(StringComparer.Ordinal);

    private static string Unescaped(Answer answer, string member) => Regex.Unescape(Text(answer, member));

    private static string Text(Answer answer, params string[] path) =>
        path.Aggregate(answer.Json, (value, name) => value.GetProperty(name)).ToString();
}
