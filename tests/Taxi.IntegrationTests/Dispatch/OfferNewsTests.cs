using System.Globalization;
using System.Net;
using System.Text.Json;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Realtime;
using Taxi.IntegrationTests.Trips;
using Taxi.Modules.Dispatch.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Dispatch;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Dispatch;

/// <summary>AC-18-t: what the drivers hear over the channel, and what the other modules get (PLAN-18 section 3.14).</summary>
public sealed class OfferNewsTests(DispatchServer fixture) : IClassFixture<DispatchServer>, IAsyncLifetime
{
    private SearchHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await SearchHost.StartAsync(fixture, DispatchMode.Sequential);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    /// <summary>One offer after the other to the first driver, and each one ends in another way.</summary>
    [Fact]
    public async Task Each_offer_and_each_end_without_his_answer_reaches_its_driver_and_no_other_one()
    {
        var (first, second, third) =
            (await _host.DriverAsync(100, signsIn: true), await _host.DriverAsync(8_200, signsIn: true), await _host.DriverAsync(8_300, signsIn: true));
        // What came of the way online is over before anybody listens.
        await _host.DeliverAsync();
        await using var one = await ChannelClient.OfAsync(first.User);
        await using var two = await ChannelClient.OfAsync(second.User);
        await using var three = await ChannelClient.OfAsync(third.User);
        var expected = new List<string>();

        // The time.
        var trip = await AskAsync();
        await _host.AdvanceAsync(15);
        await _host.RoundAsync();
        await HeardAsync("Expired");
        await _host.Trips.MoveAsync(trip, TripState.Cancelled, Guid.NewGuid());

        // Another driver took the trip, on a way that nobody asked him about.
        trip = await AskAsync();
        await _host.Trips.MoveAsync(trip, TripState.Accepted, Guid.NewGuid());
        await HeardAsync("Withdrawn");

        // A cancellation, his own rejection and his own acceptance.
        trip = await AskAsync();
        await _host.Trips.MoveAsync(trip, TripState.Cancelled, Guid.NewGuid());
        await HeardAsync("Withdrawn");
        trip = await AskAsync();
        await AnswerAsync(trip, "reject", HttpStatusCode.NoContent);
        await HeardAsync(null);
        await _host.Trips.MoveAsync(trip, TripState.Cancelled, Guid.NewGuid());
        trip = await AskAsync();
        await AnswerAsync(trip, "accept", HttpStatusCode.OK);
        await HeardAsync(null);
        await _host.Trips.MoveAsync(trip, TripState.Completed, first.Account);

        // An offer of staff to the second one, who hears of his own.
        trip = await AskAsync();
        await _host.CallAsync<IStaffDispatch>(staff => staff.OfferAsync(
            CatalogCalls.StaffWith(Permissions.Dispatch.TripAssign), trip, second.Account, Cancellation));
        await HeardAsync("Withdrawn");
        await _host.DeliverAsync();
        var chosen = (await _host.OffersAsync(trip))[^1];
        await EventHost.WaitUntilAsync(() => Offers(two).Count == 1);
        Assert.Equal([$"OfferCreated 1 {chosen.Id}"], Offers(two));
        await _host.Trips.MoveAsync(trip, TripState.Cancelled, Guid.NewGuid());
        await _host.DeliverAsync();
        await EventHost.WaitUntilAsync(() => Offers(two).Count == 2);
        Assert.Equal([$"OfferCreated 1 {chosen.Id}", $"OfferWithdrawn 2 {chosen.Id} Withdrawn"], Offers(two));

        // The end of the search, which ends an offer with it.
        trip = await AskAsync(since: 170);
        await _host.AdvanceAsync(10);
        await _host.RoundAsync();
        Assert.Equal(TripState.NoDriverFound, (await TripRows.ReadAsync(_host.Host, trip)).State);
        await HeardAsync("Expired");

        // His going offline.
        await AskAsync();
        await first.User.PostAsync("/driver/offline", new { });
        await HeardAsync("Withdrawn");

        Assert.Equal(2, Offers(two).Count);
        Assert.Empty(Offers(three));

        async Task<Guid> AskAsync(int since = 0)
        {
            await _host.DeliverAsync();
            await _host.AdvanceAsync(1);
            var asked = await _host.SearchAsync(since: since);
            await _host.RoundAsync();
            var offer = Assert.Single(await _host.OffersAsync(asked));
            Assert.Equal(first.Account, offer.DriverId);
            expected.Add($"OfferCreated 1 {offer.Id}");
            await _host.DeliverAsync();
            await EventHost.WaitUntilAsync(() => Offers(one).Count == expected.Count);
            // The message holds the offer and its deadline, and nothing else.
            var data = one.Events.Last(IsOffer).GetProperty("data");
            Assert.Equal(["deadline", "offerId"], data.EnumerateObject().Select(member => member.Name).Order(StringComparer.Ordinal));
            Assert.Equal(offer.Deadline, data.GetProperty("deadline").GetDateTimeOffset());
            return asked;
        }

        async Task HeardAsync(string? result)
        {
            if (result is not null)
            {
                expected.Add($"OfferWithdrawn 2 {expected[^1].Split(' ')[2]} {result}");
            }

            await _host.DeliverAsync();
            await EventHost.WaitUntilAsync(() => Offers(one).Count >= expected.Count);
            Assert.Equal(expected, Offers(one));
        }

        async Task AnswerAsync(Guid asked, string act, HttpStatusCode status) => Assert.Equal(
            status, (await first.User.PostOnceAsync($"/driver/offers/{(await _host.OffersAsync(asked))[0].Id}/{act}", Guid.NewGuid(), new { })).Status);
    }

    [Fact]
    public async Task The_other_modules_get_one_event_for_each_offer_and_none_of_them_holds_a_place()
    {
        _host.Mode = DispatchMode.Broadcast;
        await _host.DriverAsync(100, seconds: 95);
        await _host.DriverAsync(200, seconds: 130);
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();
        await _host.RoundAsync();
        var byRoad = await _host.OffersAsync(trip);
        _host.Trips.Catalog.Maps.Routes.Reply = PlayedMapService.Break();
        await _host.DriverAsync(300);
        await _host.GoOnAsync(5);
        var straight = (await _host.OffersAsync(trip))[^1];
        Assert.Equal((OfferOrdering.Road, OfferOrdering.StraightLine), (byRoad[0].Ordering, straight.Ordering));

        var bodies = await _host.Trips.QueryAsync<string>(
            "SELECT body::text FROM dispatch.outbox_events WHERE type = 'dispatch.offer.sent.v1' ORDER BY occurred_at, (body ->> 'arrivalSeconds')::int");

        Assert.Equal(
            [.. byRoad.Select(offer => Body(offer.Id, offer.DriverId, offer.ArrivalSeconds!.Value.ToString(CultureInfo.InvariantCulture), offer.Deadline)),
                Body(straight.Id, straight.DriverId, "null", straight.Deadline)],
            bodies.Select(Sorted));
        // Every other body of the module too: the messages, and the call for staff.
        _host.Mode = DispatchMode.Manual;
        await _host.SearchAsync();
        var all = await _host.Trips.QueryAsync<string>("SELECT body::text FROM dispatch.outbox_events");
        Assert.True(all.Count >= 7, "There are not enough bodies to read.");
        foreach (var place in (string[])["33.05", "36.05", "33.25", "\"lat", "\"lng", "pickup", "dropoff"])
        {
            Assert.DoesNotContain(all, body => body.Contains(place, StringComparison.Ordinal));
        }

        string Body(Guid id, Guid driver, string arrival, DateTimeOffset deadline) =>
            $$"""{"arrivalSeconds":{{arrival}},"deadline":{{JsonSerializer.Serialize(deadline.UtcDateTime)}},"driverId":"{{driver}}","offerId":"{{id}}","tripId":"{{trip}}"}""";
    }

    /// <summary>The messages about offers as a text: the type, the sequence, the offer, and how it ended.</summary>
    private static List<string> Offers(ChannelClient client) =>
    [
        .. client.Events.Where(IsOffer).Select(envelope => string.Join(' ', new[]
        {
            envelope.GetProperty("type").GetString(),
            envelope.GetProperty("sequence").GetInt64().ToString(CultureInfo.InvariantCulture),
            envelope.GetProperty("data").GetProperty("offerId").GetString(),
            envelope.GetProperty("data").TryGetProperty("result", out var result) ? result.GetString() : null,
        }.Where(part => part is not null))),
    ];

    private static bool IsOffer(JsonElement envelope) => envelope.GetProperty("type").GetString()!.StartsWith("Offer", StringComparison.Ordinal);

    private static string Sorted(string body) => "{" + string.Join(",", JsonDocument.Parse(body).RootElement.EnumerateObject()
        .OrderBy(member => member.Name, StringComparer.Ordinal).Select(member => $"\"{member.Name}\":{member.Value.GetRawText()}")) + "}";
}
