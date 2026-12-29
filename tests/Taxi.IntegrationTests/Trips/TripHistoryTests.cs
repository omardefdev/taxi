using System.Net;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>AC-20-o and AC-20-p: the past trips of a rider and of a driver (F-10.1, PLAN-20 section 3.9).</summary>
public sealed class TripHistoryTests(IdentityServer server) : IClassFixture<IdentityServer>, IAsyncLifetime
{
    private TripHost _host = null!;

    public async ValueTask InitializeAsync() => _host = await StartAsync(server);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    /// <summary>F-10/AC-1.</summary>
    [Fact]
    public async Task Forty_five_past_trips_come_in_three_parts()
    {
        var person = await _host.RiderAsync();
        var past = new List<Guid>();
        for (var count = 0; count < 45; count++)
        {
            past.Add(await EndedAsync(person, TripState.Cancelled));
        }

        var open = await RequestedAsync(person);
        past.Reverse();

        var first = await person.AskAsync(Address);
        // The open one ends between two questions. It is newer than the first part, so no part repeats or loses one.
        await _host.MoveAsync(open, TripState.Cancelled, Guid.Empty);
        var second = await person.AskAsync($"{Address}?cursor={first.Member("nextCursor")}");
        var third = await person.AskAsync($"{Address}?cursor={second.Member("nextCursor")}");

        Assert.Equal((20, 20, 5), (IdsOf(first).Count, IdsOf(second).Count, IdsOf(third).Count));
        Assert.Equal(past, [.. IdsOf(first), .. IdsOf(second), .. IdsOf(third)]);
        Assert.Equal("", third.Member("nextCursor"));
        Assert.Equal([open, .. past], IdsOf(await person.AskAsync($"{Address}?limit=100")));
        Assert.Equal(open, Assert.Single(IdsOf(await person.AskAsync($"{Address}?limit=1"))));
    }

    [Fact]
    public async Task A_rider_reads_each_result_and_no_open_trip()
    {
        var person = await _host.RiderAsync();
        var none = await EndedAsync(person, TripState.NoDriverFound);
        var cancelled = await EndedAsync(person, TripState.Cancelled);
        // Two drivers gave it back, and the rider finds it once, with its end.
        var third = await RequestedAsync(person);
        var vehicle = await _host.AddVehicleAsync();
        foreach (var driver in (Guid[])[Guid.NewGuid(), Guid.NewGuid()])
        {
            await _host.AcceptAsync(third, driver, vehicle);
            await _host.GiveBackAsync(third, driver);
        }

        await _host.MoveAsync(third, TripState.Completed, Guid.NewGuid());
        await _host.SetAsync("cfg.trip.max_active_per_rider", "2");
        await RequestedAsync(person);
        await _host.MoveAsync(await RequestedAsync(person), TripState.AwaitingPayment, Guid.NewGuid());

        var list = await person.AskAsync(Address);

        Assert.Equal([third, cancelled, none], IdsOf(list));
        Assert.Equal(["Completed 380.00 SYP", "Cancelled", "NoDriverFound"], ItemsOf(list).Select(Tell));
        Assert.Equal(["True", "False", "False"], ItemsOf(list).Select(item => item.GetProperty("canBeRated").ToString()));
        Assert.Equal(["id", "number", "result", "requestedAt", "endedAt", "serviceTypeName", "pickup", "dropoff", "finalFare", "canBeRated"],
            ItemsOf(list)[0].EnumerateObject().Select(member => member.Name));
        foreach (var item in ItemsOf(list))
        {
            var trip = await TripRows.ReadAsync(_host.Host, item.GetProperty("id").GetGuid());
            Assert.Equal(
                (trip.Number, trip.RequestedAt, trip.EndedAt ?? trip.CancelledAt ?? trip.NoDriverFoundAt, """{"lat":33.05,"lng":36.05}""", """{"lat":33.25,"lng":36.05}"""),
                (item.GetProperty("number").GetInt64(), item.GetProperty("requestedAt").GetDateTimeOffset(), item.GetProperty("endedAt").GetDateTimeOffset(),
                    item.GetProperty("pickup").ToString(), item.GetProperty("dropoff").ToString()));
        }

        // The name of the service type is in the language of the reader, as it was at the request.
        Assert.All(ItemsOf(list), item => Assert.Equal("اقتصادي", item.GetProperty("serviceTypeName").GetString()));
        person.Language = "en";
        Assert.All(ItemsOf(await person.AskAsync(Address)), item => Assert.Equal("Economy", item.GetProperty("serviceTypeName").GetString()));
    }

    /// <summary>F-10/BR-4.</summary>
    [Fact]
    public async Task A_driver_reads_what_he_drove_lost_and_gave_back()
    {
        var (person, chauffeur, vehicle) = (await _host.RiderAsync(), await _host.DriverAsync(), await _host.AddVehicleAsync());
        var driver = await _host.AccountOfAsync(chauffeur);
        // Two of one rider that he gave back. The first one goes on with somebody else, and the second one ends without a driver.
        var given = await RequestedAsync(person);
        await _host.AcceptAsync(given, driver, vehicle);
        await _host.GiveBackAsync(given, driver);
        var gaveBackAt = _host.Clock.GetUtcNow();
        _host.Clock.Advance(TimeSpan.FromMinutes(1));
        await _host.MoveAsync(given, TripState.Completed, Guid.NewGuid());
        var lost = await RequestedAsync(person);
        await _host.AcceptAsync(lost, driver, vehicle);
        await _host.GiveBackAsync(lost, driver);
        await _host.MoveAsync(lost, TripState.NoDriverFound, Guid.Empty);
        // One that staff cancelled while he held it, and one that he drove.
        var cancelled = await RequestedAsync(person);
        await _host.AcceptAsync(cancelled, driver, vehicle);
        await _host.MoveAsync(cancelled, TripState.Cancelled, Guid.Empty);
        var drove = await EndedAsync(person, TripState.Completed, driver);
        // And one that he holds, one that never had a driver, and one of somebody else.
        await EndedAsync(person, TripState.NoDriverFound);
        await EndedAsync(person, TripState.Completed);
        await _host.MoveAsync(await RequestedAsync(person), TripState.InProgress, driver);

        var list = await chauffeur.AskAsync(Address);

        Assert.Equal([drove, cancelled, lost, given], IdsOf(list));
        Assert.Equal(["Completed 380.00 SYP", "Cancelled", "GivenBack", "GivenBack"], ItemsOf(list).Select(Tell));
        foreach (var item in ItemsOf(list))
        {
            var isGiven = item.GetProperty("result").GetString() == "GivenBack";
            Assert.Equal(isGiven ? ("", "") : ("""{"lat":33.05,"lng":36.05}""", """{"lat":33.25,"lng":36.05}"""), (item.GetProperty("pickup").ToString(), item.GetProperty("dropoff").ToString()));
            // He hears nothing of a rating.
            Assert.Equal("", item.GetProperty("canBeRated").ToString());
        }

        // It ended for him when he gave it back, and the trip itself is not his any more.
        Assert.True((ItemsOf(list)[3].GetProperty("endedAt").GetDateTimeOffset() - gaveBackAt).Duration() < TimeSpan.FromMilliseconds(1));
        Assert.Equal("404 common.not_found", await chauffeur.TryAsync($"{Address}/{given}"));
        Assert.Equal("404 common.not_found", await chauffeur.TryAsync($"{Address}/{given}/invoice"));

        // The two sources come in one order, also over the edge of a part.
        var parts = new List<Guid>();
        for (var cursor = ""; parts.Count < 5;)
        {
            var part = await chauffeur.AskAsync($"{Address}?limit=1{cursor}");
            parts.Add(Assert.Single(IdsOf(part)));
            if (part.Member("nextCursor") is not { Length: > 0 } next)
            {
                break;
            }

            cursor = $"&cursor={next}";
        }

        Assert.Equal([drove, cancelled, lost, given], parts);
    }

    /// <summary>The history says what the path of the rating will say.</summary>
    [Fact]
    public async Task A_trip_can_be_rated_until_its_window_ends_or_it_has_a_rating()
    {
        var person = await _host.RiderAsync();
        var (first, second) = (await EndedAsync(person, TripState.Completed), await EndedAsync(person, TripState.Completed));
        Assert.Equal(["True", "True"], await CanAsync());

        Assert.Equal("200", AppUser.Short(await StepAsync(person, second, "rating", new { stars = 5 })));
        Assert.Equal(["False", "True"], await CanAsync());

        var ends = (await TripRows.ReadAsync(_host.Host, first)).RatingEndsAt!.Value;
        await _host.AdvanceAsync(ends - _host.Clock.GetUtcNow(), person);
        Assert.Equal(["False", "True"], await CanAsync());
        _host.Clock.Advance(TimeSpan.FromMicroseconds(2));
        Assert.Equal(["False", "False"], await CanAsync());

        async Task<IEnumerable<string>> CanAsync() => ItemsOf(await person.AskAsync(Address)).Select(item => item.GetProperty("canBeRated").ToString());
    }

    [Fact]
    public async Task A_wrong_question_is_refused_and_everybody_reads_the_own_list()
    {
        var (person, chauffeur) = (await _host.RiderAsync(), await _host.DriverAsync());
        var id = await EndedAsync(person, TripState.Completed);

        foreach (var query in (string[])["limit=0", "limit=101", "limit=x", "cursor=x"])
        {
            Assert.Equal((query, "400 common.validation_failed"), (query, await person.TryAsync($"{Address}?{query}")));
        }

        // F-10/AC-2.
        var stranger = await _host.RiderAsync();
        Assert.Equal("404 common.not_found", await stranger.TryAsync($"{Address}/{id}"));
        foreach (var somebody in new[] { stranger, chauffeur })
        {
            var list = await somebody.AskAsync(Address);
            Assert.Equal((HttpStatusCode.OK, """{"items":[],"nextCursor":null}"""), (list.Status, list.Text));
        }

        Assert.Equal("401 identity.session_expired", await _host.Catalog.Stranger().TryAsync(Address));
    }

    /// <summary>A trip that begins a second after the one before, because the order of a list is the order of the requests.</summary>
    private async Task<Guid> RequestedAsync(AppUser rider)
    {
        _host.Clock.Advance(TimeSpan.FromSeconds(1));
        return await TripRows.SearchAsync(
            _host.Host, _host.Clock.GetUtcNow(), serviceType: _host.Type, rider: await _host.AccountOfAsync(rider), fareRule: _host.Rule,
            name: new("اقتصادي", "Economy"));
    }

    private async Task<Guid> EndedAsync(AppUser rider, TripState state, Guid? driver = null)
    {
        var id = await RequestedAsync(rider);
        await _host.MoveAsync(id, state, driver ?? Guid.NewGuid());
        return id;
    }

    private static string Tell(System.Text.Json.JsonElement item) => item.GetProperty("finalFare") is { ValueKind: System.Text.Json.JsonValueKind.Object } fare
        ? $"{item.GetProperty("result")} {fare.GetProperty("amount")} {fare.GetProperty("currency")}"
        : item.GetProperty("result").ToString();

    private static IReadOnlyList<System.Text.Json.JsonElement> ItemsOf(Answer list)
    {
        Assert.True(list.Status == HttpStatusCode.OK, list.Text);
        return [.. list.Json.GetProperty("items").EnumerateArray()];
    }

    private static IReadOnlyList<Guid> IdsOf(Answer list) => [.. ItemsOf(list).Select(item => item.GetProperty("id").GetGuid())];
}
