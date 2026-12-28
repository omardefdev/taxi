using System.Net;
using System.Text.Json;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.IntegrationTests.Trips;
using Taxi.Modules.Dispatch.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Dispatch;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Dispatch;

/// <summary>AC-18-k: what a driver reads of an offer, and his no (PLAN-18 section 3.7).</summary>
public sealed class OfferPathTests(DispatchServer fixture) : IClassFixture<DispatchServer>, IAsyncLifetime
{
    private const string Current = "/driver/offers/current";

    private SearchHost _host = null!;

    public async ValueTask InitializeAsync() => _host = await SearchHost.StartAsync(fixture);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task A_driver_reads_his_offer_with_everything_that_he_needs_to_decide()
    {
        var driver = await _host.DriverAsync(700, seconds: 95, road: 1_250, signsIn: true);
        Assert.Equal("""{"offer":null}""", (await driver.User.AskAsync(Current)).Text);
        var rider = await _host.Trips.RiderAsync();
        // Made by its path, so the names of the service type are those of the catalog.
        var trip = await _host.Trips.SearchAsync(rider);
        await _host.DeliverAsync();
        await _host.RoundAsync();
        await _host.AdvanceAsync(4.5);

        var offer = Assert.Single(await _host.OffersAsync(trip));
        var answer = await driver.User.AskAsync(Current);
        AssertCard(
            $$"""
            {
              "offer": {
                "id": "{{offer.Id}}",
                "deadline": {{JsonSerializer.Serialize(offer.Deadline.UtcDateTime)}},
                "secondsLeft": 10,
                "arrival": { "durationSeconds": 95, "distanceMetres": 1250, "foundBy": "Road" },
                "pickup": { "lat": 33.05, "lng": 36.05 },
                "dropoff": { "lat": 33.25, "lng": 36.05 },
                "plannedRoute": { "distanceMetres": 10000, "durationSeconds": 960 },
                "estimatedFare": { "amount": "380.00", "currency": "SYP" },
                "serviceType": "اقتصادي",
                "paymentMethod": "Cash"
              }
            }
            """,
            answer);

        // The language of the app decides about the name.
        Assert.Equal("Economy", (await InEnglishAsync(driver)).GetProperty("serviceType").GetString());
    }

    [Fact]
    public async Task By_the_straight_line_the_card_has_metres_and_no_arrival_time()
    {
        var driver = await _host.DriverAsync(700, signsIn: true);
        _host.Trips.Catalog.Maps.Routes.Reply = PlayedMapService.Break();
        await _host.SearchAsync();
        await _host.RoundAsync();

        var arrival = (await CardAsync(driver)).GetProperty("arrival");

        Assert.Equal("""{"distanceMetres":700,"durationSeconds":null,"foundBy":"StraightLine"}""", Sorted(arrival));
    }

    [Fact]
    public async Task Nobody_but_a_driver_has_the_paths()
    {
        var driver = await _host.DriverAsync(100, signsIn: true);
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();
        var offer = Assert.Single(await _host.OffersAsync(trip)).Id;
        // A cookie of the panel is no session of an app, so a staff member is a stranger here too.
        var (rider, stranger) = (await _host.Trips.RiderAsync(), _host.Trips.Catalog.Stranger());

        foreach (var (user, expected) in new[] { (rider, "404 common.not_found"), (stranger, "401 identity.session_expired") })
        {
            Assert.Equal(expected, AppUser.Short(await user.AskAsync(Current)));
            Assert.Equal(expected, AppUser.Short(await user.PostOnceAsync(Accept(offer), Guid.NewGuid(), new { })));
            Assert.Equal(expected, AppUser.Short(await user.PostAsync(Reject(offer), new { })));
        }

        Assert.Equal([driver.Account], await _host.AskedAsync(trip));
    }

    /// <summary>F-05/AC-8.</summary>
    [Fact]
    public async Task The_offer_of_another_driver_is_as_unknown_as_none()
    {
        var (driver, other) = (await _host.DriverAsync(100, signsIn: true), await _host.DriverAsync(2_500, signsIn: true));
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();
        var offer = Assert.Single(await _host.OffersAsync(trip)).Id;

        foreach (var id in (Guid[])[offer, Guid.NewGuid()])
        {
            Assert.Equal("404 common.not_found", AppUser.Short(await other.User.PostOnceAsync(Accept(id), Guid.NewGuid(), new { })));
            Assert.Equal("404 common.not_found", AppUser.Short(await other.User.PostAsync(Reject(id), new { })));
        }

        Assert.Equal([driver.Account], await _host.AskedAsync(trip));
        Assert.Equal(TripState.Searching, (await TripRows.ReadAsync(_host.Host, trip)).State);
    }

    /// <summary>F-06/AC-3.</summary>
    [Fact]
    public async Task A_rejection_frees_the_slot_and_the_driver_never_gets_the_trip_again()
    {
        _host.Mode = DispatchMode.Sequential;
        var (first, second) = (await _host.DriverAsync(100, signsIn: true), await _host.DriverAsync(200));
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();
        var offer = Assert.Single(await _host.OffersAsync(trip)).Id;
        await _host.AdvanceAsync(3);

        Assert.Equal(HttpStatusCode.NoContent, (await first.User.PostAsync(Reject(offer), new { })).Status);

        // The search is due at this moment, and not at the end of the offer.
        Assert.Equal(_host.Now, (await _host.SearchOfAsync(trip)).DueAt);
        Assert.Equal((OfferResult.Rejected, _host.Now), await _host.OffersAsync(trip) is [var rejected] ? (rejected.Result, rejected.EndedAt) : default);
        await _host.RoundAsync();
        Assert.Equal("1 Rejected, 2 Open", await _host.TellAsync(trip, first, second));

        // The second one lets his end, and the first one stays out until the end of the search.
        await _host.GoOnAsync(40);
        Assert.Equal("1 Rejected, 2 Expired", await _host.TellAsync(trip, first, second));

        // Nothing is left to reject, so the answer stays the same.
        Assert.Equal(HttpStatusCode.NoContent, (await first.User.PostAsync(Reject(offer), new { })).Status);

        Assert.Equal("1 Rejected, 2 Expired", await _host.TellAsync(trip, first, second));
        // Another trip asks him again.
        Assert.Contains(first.Account, await AskedForAnotherAsync());

        async Task<IReadOnlyList<Guid>> AskedForAnotherAsync()
        {
            var another = await _host.SearchAsync();
            await _host.RoundAsync();
            return await _host.AskedAsync(another);
        }
    }

    [Fact]
    public async Task A_rejection_after_the_end_of_the_offer_changes_nothing()
    {
        var driver = await _host.DriverAsync(100, signsIn: true);
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();
        var offer = Assert.Single(await _host.OffersAsync(trip)).Id;
        await _host.AdvanceAsync(15);

        // No round has noted the end yet, and the time counts all the same.
        Assert.Equal(HttpStatusCode.NoContent, (await driver.User.PostAsync(Reject(offer), new { })).Status);
        Assert.Equal("1 Open", await _host.TellAsync(trip, driver));
        await _host.RoundAsync();
        Assert.Equal("1 Expired", await _host.TellAsync(trip, driver));
        Assert.Equal(HttpStatusCode.NoContent, (await driver.User.PostAsync(Reject(offer), new { })).Status);
        Assert.Equal("1 Expired", await _host.TellAsync(trip, driver));
    }

    [Fact]
    public async Task Who_may_not_take_the_trip_any_more_reads_nothing_of_it()
    {
        var driver = await _host.DriverAsync(100, signsIn: true);
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();
        await _host.AdvanceAsync(14.999);
        Assert.Equal(0, (await CardAsync(driver)).GetProperty("secondsLeft").GetInt32());

        // The time is over, and no round has noted it.
        await _host.AdvanceAsync(0.001);
        await NothingAsync();
        await _host.RoundAsync();
        await NothingAsync();

        // The trip was cancelled, and its event has not come.
        await _host.Trips.MoveAsync(trip, TripState.Cancelled, Guid.NewGuid());
        await _host.DeliverAsync();
        var another = await _host.SearchAsync();
        await _host.RoundAsync();
        Assert.Equal(JsonValueKind.Object, (await CardAsync(driver)).ValueKind);
        await _host.Trips.MoveAsync(another, TripState.Cancelled, Guid.NewGuid());
        Assert.Equal([driver.Account], await _host.AskedAsync(another));
        await NothingAsync();

        // The trip searches again, and this offer is of its search before.
        await _host.DeliverAsync();
        var (last, winner) = (await _host.SearchAsync(), await _host.DriverAsync(200));
        await _host.RoundAsync();
        Assert.Equal(JsonValueKind.Object, (await CardAsync(driver)).ValueKind);
        Assert.Equal(AcceptOutcome.Done, await _host.Trips.AcceptAsync(last, winner.Account, _host.Vehicle));
        await _host.Trips.GiveBackAsync(last, winner.Account);
        Assert.Contains(driver.Account, await _host.AskedAsync(last));
        await NothingAsync();

        async Task NothingAsync() => Assert.Equal("""{"offer":null}""", (await driver.User.AskAsync(Current)).Text);
    }

    [Fact]
    public void The_description_of_a_card_names_no_rider()
    {
        var card = JsonDocument.Parse(Repository.Read("api/openapi.v1.json")).RootElement
            .GetProperty("components").GetProperty("schemas").GetProperty("OfferAnswer").GetProperty("properties");

        Assert.Equal(
            [
                "arrival", "deadline", "dropoff", "estimatedFare", "id", "paymentMethod", "pickup", "plannedRoute", "secondsLeft", "serviceType",
            ],
            card.EnumerateObject().Select(member => member.Name).Order(StringComparer.Ordinal));
    }

    private static string Accept(Guid offer) => $"/driver/offers/{offer}/accept";

    private static string Reject(Guid offer) => $"/driver/offers/{offer}/reject";

    private static async Task<JsonElement> CardAsync(Worker driver) => (await driver.User.AskAsync(Current)).Json.GetProperty("offer");

    private async Task<JsonElement> InEnglishAsync(Worker driver)
    {
        using var client = _host.Host.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1{Current}");
        request.Headers.Add("Authorization", "Bearer " + driver.User.AccessToken);
        foreach (var (name, value) in new[] { ("Accept-Language", "en"), ("X-App", "driver"), ("X-App-Version", "1.0.0"), ("X-App-Platform", "android") })
        {
            request.Headers.Add(name, value);
        }

        using var answer = await client.SendAsync(request, TestContext.Current.CancellationToken);
        var text = await answer.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(answer.IsSuccessStatusCode, text);
        return JsonDocument.Parse(text).RootElement.GetProperty("offer");
    }

    private static void AssertCard(string expected, Answer answer)
    {
        Assert.Equal(HttpStatusCode.OK, answer.Status);
        Assert.Equal(Sorted(JsonDocument.Parse(expected).RootElement), Sorted(answer.Json));
    }

    /// <summary>The members in one order, so that a comparison sees the content alone.</summary>
    private static string Sorted(JsonElement element) => element.ValueKind == JsonValueKind.Object
        ? "{" + string.Join(",", element.EnumerateObject().OrderBy(member => member.Name, StringComparer.Ordinal)
            .Select(member => $"\"{member.Name}\":{Sorted(member.Value)}")) + "}"
        : element.GetRawText();
}
