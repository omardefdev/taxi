using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Trips;
using Taxi.Modules.Dispatch.Application;
using Taxi.Modules.Dispatch.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Dispatch;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Dispatch;

/// <summary>AC-18-f and AC-18-g: who may get an offer of a trip, and in which order (PLAN-18 section 3.3).</summary>
public sealed class CandidateTests(DispatchServer fixture) : IClassFixture<DispatchServer>, IAsyncLifetime
{
    private SearchHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await SearchHost.StartAsync(fixture);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task Each_condition_leaves_a_driver_out_alone()
    {
        var names = new Dictionary<Guid, string>();
        var silent = await NamedAsync("silent", 100);
        _host.FallSilent(silent);
        await _host.AdvanceAsync(61);

        var trip = await _host.RequestAsync();
        await NamedAsync("ready", 110);
        await NamedAsync("at the edge", 1_990);
        await NamedAsync("beyond the radius", 2_010);

        // One is offline, and one went online after the last place that he sent.
        var offline = await _host.AddAsync(120, _host.Vehicle);
        await _host.SendAsync(offline);
        var early = await _host.AddAsync(130, _host.Vehicle);
        await _host.SendAsync(early);
        await _host.AdvanceAsync(1);
        await _host.GoOnlineAsync(early);
        (names[offline.Account], names[early.Account]) = ("offline", "early");

        var busy = await NamedAsync("in a trip", 140);
        Assert.Equal(AcceptOutcome.Done, await _host.Trips.AcceptAsync(await _host.RequestAsync(), busy.Account, _host.Vehicle));
        var gaveBack = await NamedAsync("gave it back", 150);
        Assert.Equal(AcceptOutcome.Done, await _host.Trips.AcceptAsync(trip, gaveBack.Account, _host.Vehicle));
        await _host.Trips.GiveBackAsync(trip, gaveBack.Account);

        await OfferedAsync(await NamedAsync("asked for another trip", 160), Guid.NewGuid(), OfferResult.Open);
        await OfferedAsync(await NamedAsync("rejected", 170), trip, OfferResult.Rejected);
        await OfferedAsync(await NamedAsync("let it end", 180), trip, OfferResult.Expired);
        await OfferedAsync(await NamedAsync("withdrawn", 190), trip, OfferResult.Withdrawn);
        await OfferedAsync(await NamedAsync("rejected another trip", 200), Guid.NewGuid(), OfferResult.Rejected);

        await NamedAsync("without a vehicle", 210, hasVehicle: false);
        var switchedOff = await _host.Trips.AddVehicleAsync();
        await NamedAsync("vehicle is off", 220, switchedOff);
        await _host.Trips.CallAsync<IVehicles>(vehicles => vehicles.SwitchAsync(Actor.System, switchedOff, isActive: false, 1, Cancellation));
        await NamedAsync("other service type", 230, await OtherTypeAsync());

        Assert.Equal(["ready", "withdrawn", "rejected another trip", "at the edge"], await FoundAsync());

        async Task<Worker> NamedAsync(string name, int metres, Guid? vehicle = null, bool hasVehicle = true)
        {
            var driver = await _host.DriverAsync(metres, vehicle: vehicle, hasVehicle: hasVehicle);
            names[driver.Account] = name;
            return driver;
        }

        async Task<IEnumerable<string>> FoundAsync() => (await FindAsync(trip)).Select(candidate => names[candidate.Driver.DriverId]);
    }

    /// <summary>C-02/AC-3: who is nearer by the straight line can be later on the roads.</summary>
    [Fact]
    public async Task The_arrival_time_orders_them_and_without_a_road_nobody_comes()
    {
        var near = await _host.DriverAsync(400, seconds: 480, road: 4_100);
        var far = await _host.DriverAsync(1_800, seconds: 240, road: 2_500);
        var second = await _host.AddAsync(900, await _host.Trips.AddVehicleAsync());
        _host.Lead(second, 300, 1_200);
        await _host.GoOnlineAsync(second);
        await _host.SendAsync(second);
        var island = await _host.DriverAsync(50);
        _host.Lead(island, seconds: null);
        var trip = await _host.RequestAsync();

        Assert.Equal(
            [
                new(new(far.Account, 1, 240, 2_500, OfferOrdering.Road), _host.Vehicle),
                new(new(second.Account, 2, 300, 1_200, OfferOrdering.Road), second.Vehicle!.Value),
                new(new(near.Account, 3, 480, 4_100, OfferOrdering.Road), _host.Vehicle),
            ],
            await FindAsync(trip));

        // Without the route service the straight line orders, and nobody knows an arrival time.
        _host.Trips.Catalog.Maps.Routes.Reply = PlayedMapService.Break();
        Assert.Equal(
            [
                new(new(island.Account, 1, null, 50, OfferOrdering.StraightLine), _host.Vehicle),
                new(new(near.Account, 2, null, 400, OfferOrdering.StraightLine), _host.Vehicle),
                new(new(second.Account, 3, null, 900, OfferOrdering.StraightLine), second.Vehicle!.Value),
                new(new(far.Account, 4, null, 1_800, OfferOrdering.StraightLine), _host.Vehicle),
            ],
            await FindAsync(trip));
    }

    [Fact]
    public async Task Only_the_hundred_nearest_who_may_get_an_offer_are_in_the_question()
    {
        // The farther one is the sooner here, so the question alone decides who is left out. The first five have no vehicle.
        var drivers = new List<Worker>();
        for (var number = 0; number < 120; number++)
        {
            drivers.Add(await _host.DriverAsync(100 + (10 * number), seconds: 500 - number, hasVehicle: number >= 5));
        }

        var found = await FindAsync(await _host.RequestAsync());

        Assert.Equal(drivers.Skip(5).Take(100).Reverse().Select(driver => driver.Account), found.Select(candidate => candidate.Driver.DriverId));
        // The places of the question are the hundred and the pickup point.
        Assert.Equal(101, Assert.Single(_host.Questions).Split('?')[0].Split(';').Length);
    }

    [Fact]
    public async Task Nobody_near_means_no_question_to_the_route_service()
    {
        await _host.DriverAsync(3_000);

        Assert.Empty(await FindAsync(await _host.RequestAsync()));
        Assert.Empty(_host.Questions);
    }

    private async Task<IReadOnlyList<Candidate>> FindAsync(Guid trip)
    {
        var search = Assert.IsType<TripSearch>(await _host.FindAsync(trip));
        return await _host.Trips.Catalog.CallAsync<Candidates, IReadOnlyList<Candidate>>(
            candidates => candidates.FindAsync(search, radiusMetres: 2_000, Cancellation));
    }

    /// <summary>An offer that this driver got before, with what became of it.</summary>
    private async Task OfferedAsync(Worker driver, Guid trip, OfferResult result)
    {
        await using var scope = _host.Host.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<ISearchStore>();
        // An earlier search, so that it is not in the way of another offer of the same trip.
        var search = Search.Begin(SearchRows.Trip(_host.Now, trip, version: Random.Shared.NextInt64(1_000, long.MaxValue)), SearchRows.Terms, _host.Now);
        search.Finish(SearchEnd.Accepted, _host.Now);
        store.Add(search);
        await store.SaveAsync(Cancellation);
        var offer = SearchRows.Offer(search, _host.Now, driver.Account);
        store.Add(offer);
        await store.SaveAsync(Cancellation);
        if (result != OfferResult.Open)
        {
            offer.Finish(result, _host.Now);
            await store.SaveAsync(Cancellation);
        }
    }

    private async Task<Guid> OtherTypeAsync()
    {
        var type = await _host.Trips.Catalog.AddTypeAsync(CatalogCalls.TypeForm("آخر", "Other"));
        var seats = await _host.Trips.Catalog.CallAsync<IVehicleTypes, Guid>(
            types => types.AddAsync(Actor.System, CatalogCalls.SeatsForm(), Cancellation));
        return await _host.Trips.Catalog.CallAsync<IVehicles, Guid>(
            vehicles => vehicles.AddAsync(Actor.System, CatalogCalls.VehicleForm(seats, type), Cancellation));
    }
}
