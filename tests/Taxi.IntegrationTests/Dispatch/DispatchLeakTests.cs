using System.Globalization;
using System.Net;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Staff;
using Taxi.IntegrationTests.Support;
using Taxi.IntegrationTests.Trips;
using Taxi.Shared.Catalog;
using Taxi.Shared.Dispatch;
using Taxi.Shared.Primitives;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Dispatch;

/// <summary>
/// AC-18-t: after searches in every mode, with each answer and each end, no place and no name of the rider is in the log at
/// its finest level, in an event, in a message, in the audit log, in the answer of an error or in a row of the module.
/// </summary>
public sealed class DispatchLeakTests(DispatchServer fixture) : IClassFixture<DispatchServer>
{
    private const string Name = "Zqrider راكبة";

    private static readonly GeoPoint Pickup = new(33.057483, 36.061357);
    private static readonly GeoPoint Dropoff = new(33.217483, 36.081357);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task No_place_and_no_name_of_a_search_is_where_it_does_not_belong()
    {
        await using var host = await SearchHost.StartAsync(fixture);
        var rider = await host.Trips.RiderAsync();
        Assert.Equal(HttpStatusCode.OK, (await rider.PatchAsync("/rider/profile", new { name = Name })).Status);
        var (first, second) = (await host.DriverAsync(937, signsIn: true), await host.DriverAsync(1_213, signsIn: true));
        var cards = new List<string>();
        var refusals = new List<string>();

        // A rejection, the time of an offer, and an acceptance that comes twice, once without its key.
        await UseAsync(DispatchMode.Sequential);
        var trip = await AskAsync();
        await AnswerAsync(first, trip, "reject", "204");
        await host.RoundAsync();
        await host.AdvanceAsync(15);
        await AnswerAsync(second, trip, "accept", "409 dispatch.offer_no_longer_open");
        await EndAsync(trip, TripState.Cancelled);
        trip = await AskAsync();
        refusals.Add((await first.User.PostAsync($"/driver/offers/{(await host.OffersAsync(trip))[0].Id}/accept", new { pickup = "33.057483" })).Text);
        await AnswerAsync(first, trip, "accept", "200");
        await EndAsync(trip, TripState.Completed, first.Account);

        // A broadcast that its rider cancels, and one that nobody wins, while the route service is away.
        await UseAsync(DispatchMode.Broadcast);
        trip = await AskAsync();
        Assert.Equal("204", AppUser.Short(await TripHost.StepAsync(rider, trip, "cancel", new { reason = "rider_changed_mind" })));
        await host.DeliverAsync();
        await AnswerAsync(second, trip, "accept", "409 dispatch.offer_no_longer_open");
        var estimate = await EstimateAsync();
        var routes = host.Trips.Catalog.Maps.Routes;
        var reply = routes.Reply;
        routes.Reply = PlayedMapService.Break();
        trip = await AskAsync(estimate);
        await host.AdvanceAsync(180);
        await host.RoundAsync();
        Assert.Equal(TripState.NoDriverFound, (await TripRows.ReadAsync(host.Host, trip)).State);
        routes.Reply = reply;

        // Staff choose, and are refused.
        await UseAsync(DispatchMode.Manual);
        trip = await AskAsync();
        await StaffAsync(trip, first.Account, "");
        await StaffAsync(trip, Guid.NewGuid(), "dispatch.driver_not_available The driver is offline.");
        await StaffAsync(Guid.NewGuid(), first.Account, "dispatch.trip_not_searching");
        await CardAsync(first);
        await EndAsync(trip, TripState.Cancelled);

        var places = (string[])[.. ((GeoPoint[])[Pickup, Dropoff, first.Place, second.Place]).SelectMany(Marks), "uxi|", "qaqedA"];
        var lines = host.Trips.Catalog.Maps.Log.Lines;
        var events = await host.Trips.QueryAsync<string>(
            "SELECT body::text FROM dispatch.outbox_events UNION ALL SELECT body::text FROM trips.outbox_events");
        var entries = await host.Trips.QueryAsync<string>("SELECT entry::text FROM support.audit_entries AS entry WHERE action LIKE 'dispatch.%'");
        var rows = new List<string>();
        foreach (var table in await host.Trips.QueryAsync<string>("SELECT tablename::text FROM pg_tables WHERE schemaname = 'dispatch'"))
        {
            var found = await host.Trips.QueryAsync<string>($"SELECT concat('{table} ', kept::text) FROM dispatch.{table} AS kept");
            Assert.True(found.Count > 0, $"The table {table} has no row to read.");
            rows.AddRange(found);
        }

        Assert.Single(entries);
        Assert.Equal(5, refusals.Count);
        Assert.True(events.Count > 30, "There are not enough events to read.");
        Assert.Contains(lines, line => line.Contains("INSERT INTO dispatch.trip_offers", StringComparison.Ordinal));
        foreach (var (name, texts) in ((string, IReadOnlyList<string>)[])
            [("log", lines), ("events", events), ("audit log", entries), ("errors", refusals), ("rows", rows)])
        {
            Assert.All((string[])[.. places, "zqrider", "راكبة"], part => Assert.False(
                texts.Any(text => text.Contains(part, StringComparison.OrdinalIgnoreCase)), $"{name}: {part}"));
        }

        // The search sees what is there: the card has the two points of the trip, and the name stands in the account alone.
        Assert.All(cards, card => Assert.All(Marks(Pickup).Concat(Marks(Dropoff)), mark => Assert.Contains(mark, card, StringComparison.Ordinal)));
        Assert.DoesNotContain(cards, card => card.Contains("Zqrider", StringComparison.Ordinal));
        Assert.Equal([Name], await host.Trips.QueryAsync<string>($"SELECT name FROM identity.riders WHERE name = '{Name}'"));

        async Task UseAsync(DispatchMode mode) => Assert.Single(await host.Trips.QueryAsync<Guid>(
            $"UPDATE catalog.service_types SET mode = '{mode}' WHERE id = '{host.Trips.Type}' RETURNING id"));

        async Task<Guid> EstimateAsync() =>
            (await EstimateHost.EstimateAsync(rider, Pickup, Dropoff)).Single(item => item.Type == host.Trips.Type).Id;

        async Task<Guid> AskAsync(Guid? estimated = null)
        {
            await host.AdvanceAsync(1);
            var answer = await TripHost.RequestAsync(rider, estimated ?? await EstimateAsync());
            Assert.True(answer.Status == HttpStatusCode.Created, answer.Text);
            await host.DeliverAsync();
            await host.RoundAsync();
            return answer.Json.GetProperty("id").GetGuid();
        }

        async Task EndAsync(Guid id, TripState state, Guid? driver = null)
        {
            await host.Trips.MoveAsync(id, state, driver ?? Guid.NewGuid());
            await host.DeliverAsync();
        }

        async Task CardAsync(Worker driver) => cards.Add((await driver.User.AskAsync("/driver/offers/current")).Text);

        async Task AnswerAsync(Worker driver, Guid id, string act, string expected)
        {
            if (expected.Length == 3)
            {
                await CardAsync(driver);
            }

            var offer = (await host.OffersAsync(id)).Last(offer => offer.DriverId == driver.Account).Id;
            var answer = await driver.User.PostOnceAsync($"/driver/offers/{offer}/{act}", Guid.NewGuid(), new { });
            Assert.Equal(expected, answer.Status == HttpStatusCode.OK ? "200" : AppUser.Short(answer));
            if (expected.Length > 3)
            {
                refusals.Add(answer.Text);
            }
        }

        async Task StaffAsync(Guid id, Guid driver, string expected)
        {
            var staff = CatalogCalls.StaffWith([.. RoleTable.Of("OperationsSupervisor")]);
            var failure = await Record.ExceptionAsync(() => host.CallAsync<IStaffDispatch>(dispatch => dispatch.OfferAsync(staff, id, driver, Cancellation)));
            Assert.Equal(expected, await CatalogCalls.RefusalAsync(() => failure is null ? Task.CompletedTask : Task.FromException(failure)));
            if (failure is not null)
            {
                refusals.Add(failure.ToString());
            }
        }
    }

    /// <summary>The numbers of a place without their last digit, which a log could round. The longitude of a driver is a round number.</summary>
    private static IEnumerable<string> Marks(GeoPoint place) =>
        ((double[])[place.Lat, place.Lng]).Select(number => number.ToString("F6", CultureInfo.InvariantCulture)[..^1])
            .Where(text => !text.EndsWith("000", StringComparison.Ordinal));
}
