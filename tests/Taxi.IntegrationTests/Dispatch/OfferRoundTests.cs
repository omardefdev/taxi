using Taxi.IntegrationTests.Catalog;
using Taxi.Modules.Dispatch.Application;
using Taxi.Modules.Dispatch.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Dispatch;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Dispatch;

/// <summary>AC-18-i: the offers in two modes and their time (PLAN-18 sections 3.4 and 3.5). The test moves the clock.</summary>
public sealed class OfferRoundTests(DispatchServer fixture) : IClassFixture<DispatchServer>, IAsyncLifetime
{
    private SearchHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await SearchHost.StartAsync(fixture);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    /// <summary>F-05/AC-1.</summary>
    [Fact]
    public async Task A_broadcast_asks_the_five_who_come_soonest()
    {
        // The nearer one of them by the straight line comes later.
        var drivers = new List<Worker>();
        foreach (var seconds in (int[])[420, 60, 360, 120, 300, 180, 240])
        {
            drivers.Add(await _host.DriverAsync(2_000 - (4 * seconds), seconds, road: 10 * seconds));
        }

        var trip = await _host.SearchAsync();
        await _host.RoundAsync();

        var search = await _host.SearchOfAsync(trip);
        var offers = await _host.OffersAsync(trip);
        Assert.Equal(
            [drivers[1].Account, drivers[3].Account, drivers[5].Account, drivers[6].Account, drivers[4].Account],
            offers.Select(offer => offer.DriverId));
        Assert.Equal([60, 120, 180, 240, 300], offers.Select(offer => offer.ArrivalSeconds));
        for (var rank = 1; rank <= offers.Count; rank++)
        {
            var offer = offers[rank - 1];
            Assert.Equal(
                (trip, search.Id, _host.Vehicle, _host.Now, _host.Now.AddSeconds(15), rank, 600 * rank, OfferOrdering.Road),
                (offer.TripId, offer.SearchId, offer.VehicleId, offer.SentAt, offer.Deadline, offer.Rank!.Value, offer.PickupMetres, offer.Ordering));
            Assert.Equal((2_000, null, OfferResult.Open, null), (offer.RadiusMetres, offer.StaffId, offer.Result, offer.EndedAt));
        }

        // Nothing happens before the first of them ends, and a round more changes nothing.
        Assert.Equal(_host.Now.AddSeconds(15), search.DueAt);
        await _host.RoundAsync();
        Assert.Equal(search.RowVersion, (await _host.SearchOfAsync(trip)).RowVersion);
    }

    [Fact]
    public async Task A_slot_that_became_free_goes_to_the_next_one_at_once_and_five_stay_the_most()
    {
        var first = await _host.DriverAsync(900);
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();
        Assert.Equal([first.Account], await _host.AskedAsync(trip));

        // Six come later. Four of them fill the slots at the next look, five seconds after the last one.
        var others = new List<Worker>();
        for (var number = 1; number <= 6; number++)
        {
            others.Add(await _host.DriverAsync(100 * number));
        }

        var most = 0;
        for (var second = 1; second <= 14; second++)
        {
            await StepAsync();
            Assert.Equal(second < 5 ? 1 : 5, (await _host.AskedAsync(trip)).Count);
        }

        // The first one lets his offer end, and the fifth of the others gets one in the same round.
        await StepAsync();
        Assert.Equal(OfferResult.Expired, (await _host.OffersAsync(trip))[0].Result);
        Assert.Equal(_host.Now, (await _host.OffersAsync(trip))[0].EndedAt);
        Assert.Equal(others.Take(5).Select(driver => driver.Account), await _host.AskedAsync(trip));
        Assert.Equal(5, most);

        async Task StepAsync()
        {
            await _host.AdvanceAsync(1);
            await _host.RoundAsync();
            most = Math.Max(most, (await _host.AskedAsync(trip)).Count);
        }
    }

    /// <summary>C-02/AC-1 and C-02/AC-2.</summary>
    [Fact]
    public async Task A_sequential_search_asks_one_after_the_other()
    {
        _host.Mode = DispatchMode.Sequential;
        var (b, a) = (await _host.DriverAsync(200, seconds: 300), await _host.DriverAsync(1_500, seconds: 180));
        var trip = await _host.SearchAsync();

        await _host.RoundAsync();
        await _host.AdvanceAsync(14.999);
        await _host.RoundAsync();
        Assert.Equal("1 Open", await _host.TellAsync(trip, a, b));

        await _host.AdvanceAsync(0.001);
        await _host.RoundAsync();
        Assert.Equal("1 Expired, 2 Open", await _host.TellAsync(trip, a, b));

        // Nobody is left for the third slot, and nobody is asked twice.
        await _host.AdvanceAsync(15);
        await _host.RoundAsync();
        Assert.Equal("1 Expired, 2 Expired", await _host.TellAsync(trip, a, b));
        await _host.GoOnAsync(20);
        Assert.Equal(2, (await _host.OffersAsync(trip)).Count);
    }

    [Fact]
    public async Task One_of_two_trips_offers_the_one_driver()
    {
        var driver = await _host.DriverAsync(100);
        var (one, other) = (await _host.SearchAsync(), await _host.SearchAsync());

        await _host.RoundAsync();
        Assert.Equal(1, (await _host.AskedAsync(one)).Count + (await _host.AskedAsync(other)).Count);

        // Who let the offer of the one end is free for the other one.
        await _host.GoOnAsync(20);
        Assert.Equal(["1 Expired", "1 Open"], new[] { await _host.TellAsync(one, driver), await _host.TellAsync(other, driver) }.Order());
    }

    [Fact]
    public async Task An_offer_that_finds_its_driver_taken_is_left_out_and_the_next_one_gets_the_slot()
    {
        _host.Mode = DispatchMode.Sequential;
        var (taken, next) = (await _host.DriverAsync(100), await _host.DriverAsync(200));
        var (mine, other) = (await _host.SearchAsync(), Guid.Empty);
        _host.WhileAsking = async () =>
        {
            // Another server is a moment faster with a trip for the same driver.
            other = await _host.SearchAsync();
            var search = await _host.SearchOfAsync(other);
            await _host.CallAsync<SearchSteps>(steps => steps.AdvanceAsync(search.Id, Cancellation));
        };

        await _host.RoundAsync();

        Assert.Equal([taken.Account, next.Account], [.. await _host.AskedAsync(other), .. await _host.AskedAsync(mine)]);
    }

    [Fact]
    public async Task An_offer_ends_with_its_search_at_the_latest()
    {
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();
        await _host.GoOnAsync(174);
        var driver = await _host.DriverAsync(100);
        await _host.GoOnAsync(1);

        var offer = Assert.Single(await _host.OffersAsync(trip));
        Assert.Equal((driver.Account, _host.Now.AddSeconds(5)), (offer.DriverId, offer.Deadline));
        Assert.Equal((await _host.SearchOfAsync(trip)).EndsAt, offer.Deadline);

        await _host.GoOnAsync(4);
        Assert.Equal("1 Open", await _host.TellAsync(trip, driver));
        await _host.GoOnAsync(1);
        Assert.Equal("1 Expired", await _host.TellAsync(trip, driver));
        Assert.Equal(SearchEnd.NoDriverFound, (await _host.SearchOfAsync(trip)).Outcome);
    }

    /// <summary>C-02/AC-7.</summary>
    [Fact]
    public async Task A_new_time_for_an_offer_counts_for_the_next_trip()
    {
        _host.Mode = DispatchMode.Sequential;
        foreach (var metres in (int[])[100, 200, 300])
        {
            await _host.DriverAsync(metres);
        }

        var running = await _host.SearchAsync();
        await _host.RoundAsync();
        await _host.Trips.SetAsync("cfg.dispatch.offer_timeout_s", "20");
        var next = await _host.SearchAsync();
        await _host.RoundAsync();
        await _host.AdvanceAsync(15);
        await _host.RoundAsync();

        Assert.Equal([15, 15], (await _host.OffersAsync(running)).Select(Seconds));
        Assert.Equal([20], (await _host.OffersAsync(next)).Select(Seconds));

        static double Seconds(TripOffer offer) => (offer.Deadline - offer.SentAt).TotalSeconds;
    }

    [Fact]
    public async Task A_vehicle_that_an_offer_names_stays_in_the_catalog()
    {
        var vehicle = await _host.Trips.AddVehicleAsync();
        var driver = await _host.DriverAsync(100, vehicle: vehicle);
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();
        await _host.SetVehicleAsync(driver.Account, null);

        var refusal = await _host.Trips.RefusalAsync<IVehicles>(vehicles => vehicles.RemoveAsync(Actor.System, vehicle, 1, Cancellation));

        Assert.Equal("catalog.record_in_use An offer of a trip names it.", refusal);
        Assert.Equal(vehicle, Assert.Single(await _host.OffersAsync(trip)).VehicleId);
        // Another one of the same type goes.
        var free = await _host.Trips.AddVehicleAsync();
        Assert.Equal("", await _host.Trips.RefusalAsync<IVehicles>(vehicles => vehicles.RemoveAsync(Actor.System, free, 1, Cancellation)));
    }
}
