using System.Net;
using System.Text.Json;
using Taxi.IntegrationTests.Dispatch;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Realtime;
using Taxi.IntegrationTests.Support;
using Taxi.IntegrationTests.Tracking;
using Taxi.Shared.Primitives;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>
/// AC-17-q: a rider sees his driver in three states and nobody else does (F-07/AC-3 to AC-6, RL-5). Each rule holds
/// with the fast store and without one.
/// </summary>
public abstract class DriverOnTheMapTests(DispatchServer fixture, TestStore? store) : IAsyncLifetime
{
    /// <summary>Long enough for a hundred metres. With the store a jump between two batches is refused.</summary>
    private static readonly TimeSpan AMoment = TimeSpan.FromSeconds(10);

    private TripHost _host = null!;

    public async ValueTask InitializeAsync()
    {
        _host = await StartAsync(fixture.Apps, builder => store?.Container.AddTo(builder, store.Prefix));
        if (store is not null)
        {
            await StoreSettings.UntilItIsThereAsync(_host.Host);
        }
    }

    public async ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        await _host.DisposeAsync();
    }

    [Fact]
    public async Task A_place_reaches_the_rider_of_the_trip_and_nobody_else()
    {
        var (person, stranger) = (await _host.RiderAsync(), await _host.RiderAsync());
        var (first, second) = (await _host.DriverAsync(), await _host.DriverAsync());
        await using var rider = await ChannelClient.OfAsync(person);
        await using var other = await ChannelClient.OfAsync(stranger);
        await using var one = await ChannelClient.OfAsync(first);
        await using var two = await ChannelClient.OfAsync(second);
        // Before a trip nobody follows the driver.
        await _host.SendPlaceAsync(first, FromPickup(20));
        var (trip, elsewhere) = (await TripOfAsync(person, first), await TripOfAsync(stranger, second));

        var metres = 100;
        foreach (var state in (TripState[])[TripState.Accepted, TripState.Arrived, TripState.InProgress])
        {
            await _host.MoveAsync(trip, state, await _host.AccountOfAsync(first));
            _host.Clock.Advance(AMoment);
            await _host.SendPlaceAsync(first, FromPickup(metres));
            metres += 100;
        }

        _host.Clock.Advance(AMoment);
        await _host.SendPlaceAsync(second, FromPickup(50));
        await EventHost.WaitUntilAsync(() => Heard(rider).Count >= 3 && Heard(other).Count >= 1);

        Assert.Equal([100, 200, 300], Heard(rider).Select(MetresOf));
        Assert.All(Heard(rider), message => Assert.Equal(trip, message.GetProperty("tripId").GetGuid()));
        Assert.Equal((50, elsewhere), (MetresOf(Assert.Single(Heard(other))), Heard(other)[0].GetProperty("tripId").GetGuid()));
        Assert.Empty(Heard(one));
        Assert.Empty(Heard(two));
        // It holds the place, its direction and its moment, and the sequence grows with the moment.
        var data = Heard(rider)[^1].GetProperty("data");
        Assert.Equal(["at", "directionDegrees", "place"], data.EnumerateObject().Select(part => part.Name).Order(StringComparer.Ordinal));
        var sequences = Heard(rider).Select(message => message.GetProperty("sequence").GetInt64()).ToList();
        Assert.Equal(sequences.Order().Distinct(), sequences);
        Assert.Equal(data.GetProperty("at").GetDateTimeOffset(), DateTimeOffset.UnixEpoch.AddMicroseconds(sequences[^1]));
        // It is stored nowhere.
        foreach (var schema in (string[])["tracking", "trips", "messaging"])
        {
            Assert.Equal([0L], await _host.QueryAsync<long>(schema == "tracking"
                ? "SELECT count(*) FROM information_schema.tables WHERE table_schema = 'tracking' AND table_name = 'outbox_events'"
                : $"SELECT count(*) FROM {schema}.outbox_events WHERE body::text LIKE '%DriverLocationUpdated%'"));
        }
    }

    [Fact]
    public async Task Only_a_new_place_that_counts_and_is_the_newest_sends_something()
    {
        var (person, driver) = (await _host.RiderAsync(), await _host.DriverAsync());
        await using var rider = await ChannelClient.OfAsync(person);
        await TripOfAsync(person, driver);
        await _host.SendPlaceAsync(driver, FromPickup(100));

        // A mock location, an accuracy of 80 metres (F-07/AC-3), and a place from before.
        _host.Clock.Advance(AMoment);
        await _host.SendPlaceAsync(driver, FromPickup(500), isMock: true);
        _host.Clock.Advance(AMoment);
        var inaccurate = Points.Point(_host.Clock.GetUtcNow());
        inaccurate["accuracyMetres"] = 80;
        await driver.SendAndCountAsync(Points.BatchOf(_host.Clock.GetUtcNow(), [inaccurate]));
        await _host.SendPlaceAsync(driver, FromPickup(200), age: TimeSpan.FromSeconds(30));

        // Ten places in one batch, and the same batch again.
        _host.Clock.Advance(TimeSpan.FromSeconds(20));
        var now = _host.Clock.GetUtcNow();
        var batch = Points.BatchOf(now, [.. Enumerable.Range(1, 10).Select(number =>
        {
            var point = Points.Point(now.AddSeconds(number - 10));
            var place = FromPickup(100 + (number * 10));
            point["place"] = new System.Text.Json.Nodes.JsonObject { ["lat"] = place.Lat, ["lng"] = place.Lng };
            return point;
        })]);
        Assert.Equal("10 0", await driver.SendAndCountAsync(batch));
        Assert.Equal("0 10", await driver.SendAndCountAsync(batch));
        _host.Clock.Advance(AMoment);
        await _host.SendPlaceAsync(driver, FromPickup(210));

        await EventHost.WaitUntilAsync(() => Heard(rider).Any(message => MetresOf(message) == 210));
        Assert.Equal([100, 200, 210], Heard(rider).Select(MetresOf));
    }

    [Theory]
    [InlineData("End")]
    [InlineData("Cancel")]
    [InlineData("GiveBack")]
    public async Task After_the_end_no_place_goes_out(string end)
    {
        var (person, driver) = (await _host.RiderAsync(), await _host.DriverAsync());
        var account = await _host.AccountOfAsync(driver);
        await using var rider = await ChannelClient.OfAsync(person);
        var trip = await TripOfAsync(person, driver);
        await _host.SendPlaceAsync(driver, FromPickup(100));
        await EventHost.WaitUntilAsync(() => Heard(rider).Count >= 1);

        var state = end switch { "End" => TripState.AwaitingPayment, "Cancel" => TripState.Cancelled, _ => TripState.Searching };
        await (state == TripState.Searching ? _host.GiveBackAsync(trip, account) : _host.MoveAsync(trip, state, account));
        _host.Clock.Advance(AMoment);
        await _host.SendPlaceAsync(driver, FromPickup(200));

        // The channel works all the same, and what came before this message would be here.
        await RealtimeServer.SendNowAsync(_host.Host, Shared.Realtime.RealtimeReceiver.Rider(await _host.AccountOfAsync(person)), new Shared.Realtime.ChannelTested("after"));
        await EventHost.WaitUntilAsync(() => rider.Events.Any(message => message.GetProperty("type").GetString() == "ChannelTested"));
        Assert.Single(Heard(rider));
        Assert.Null(await ReadAsync(person, trip));
    }

    [Fact]
    public async Task The_answer_of_a_trip_holds_the_place_for_the_rider_in_the_three_states()
    {
        var (person, stranger, driver) = (await _host.RiderAsync(), await _host.RiderAsync(), await _host.DriverAsync());
        var account = await _host.AccountOfAsync(driver);
        var trip = await _host.SearchAsync(person);
        Assert.Null(await ReadAsync(person, trip));
        await _host.AcceptAsync(trip, account, await _host.AddVehicleAsync());
        // The driver never sent a place.
        Assert.Null(await ReadAsync(person, trip));

        await _host.SendPlaceAsync(driver, FromPickup(100));
        var at = _host.Clock.GetUtcNow();
        foreach (var state in (TripState[])[TripState.Accepted, TripState.Arrived, TripState.InProgress])
        {
            await _host.MoveAsync(trip, state, account);
            // F-07/AC-4 at the answer: the place stays, and its moment shows its age.
            await _host.AdvanceAsync(TimeSpan.FromMinutes(state == TripState.Accepted ? 0 : 10) + TimeSpan.FromSeconds(31), person, stranger, driver);
            var seen = await ReadAsync(person, trip);
            Assert.Equal((100, at), (MetresOf(seen!.Value), seen.Value.GetProperty("at").GetDateTimeOffset()));
            Assert.Null(await ReadAsync(driver, trip));
            // F-07/AC-6.
            Assert.Equal("404 common.not_found", await stranger.TryAsync($"{Address}/{trip}"));
        }

        // A place that does not count changes nothing.
        await _host.SendPlaceAsync(driver, FromPickup(500), isMock: true);
        Assert.Equal(100, MetresOf((await ReadAsync(person, trip))!.Value));

        await _host.MoveAsync(trip, TripState.AwaitingPayment, account);
        Assert.Null(await ReadAsync(person, trip));
        await _host.MoveAsync(trip, TripState.Completed, account);
        Assert.Null(Place((await person.AskAsync($"{Address}/{trip}")).Json));
    }

    private async Task<Guid> TripOfAsync(AppUser rider, AppUser driver)
    {
        var trip = await _host.SearchAsync(rider);
        Assert.Equal(AcceptOutcome.Done, await _host.AcceptAsync(trip, await _host.AccountOfAsync(driver), await _host.AddVehicleAsync()));
        return trip;
    }

    /// <summary>The place of the driver in the answer of a trip, which the list of the open trips has too.</summary>
    private static async Task<JsonElement?> ReadAsync(AppUser reader, Guid trip)
    {
        var one = await reader.AskAsync($"{Address}/{trip}");
        if (one.Status != HttpStatusCode.OK)
        {
            return null;
        }

        var place = Place(one.Json);
        foreach (var item in (await reader.AskAsync(Address + "/current")).Json.GetProperty("items").EnumerateArray())
        {
            Assert.Equal(place?.GetRawText(), Place(item)?.GetRawText());
        }

        return place;
    }

    private static JsonElement? Place(JsonElement trip) =>
        trip.GetProperty("driverPlace") is { ValueKind: not JsonValueKind.Null } place ? place : null;

    private static List<JsonElement> Heard(ChannelClient client) =>
        [.. client.Events.Where(message => message.GetProperty("type").GetString() == "DriverLocationUpdated")];

    /// <summary>The metres north of the pickup point, in a message or in an answer.</summary>
    private static int MetresOf(JsonElement from)
    {
        var place = (from.TryGetProperty("data", out var data) ? data : from).GetProperty("place");
        return (int)Math.Round(new GeoPoint(place.GetProperty("lat").GetDouble(), place.GetProperty("lng").GetDouble()).MetresTo(FromPickup(0)));
    }
}

/// <summary>With the fast store.</summary>
public sealed class DriverOnTheMapWithTheStoreTests(DispatchServer fixture, TestStore store)
    : DriverOnTheMapTests(fixture, store), IClassFixture<DispatchServer>, IClassFixture<TestStore>;

/// <summary>From the stored points alone.</summary>
public sealed class DriverOnTheMapFromTheTableTests(DispatchServer fixture)
    : DriverOnTheMapTests(fixture, store: null), IClassFixture<DispatchServer>;
