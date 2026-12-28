using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.IntegrationTests.Trips;
using Taxi.Modules.Dispatch.Application;
using Taxi.Modules.Dispatch.Domain;
using Taxi.Modules.Dispatch.Infrastructure;
using Taxi.Modules.Tracking.Application;
using Taxi.Persistence;
using Taxi.Persistence.Events;
using Taxi.Shared;
using Taxi.Shared.Catalog;
using Taxi.Shared.Dispatch;
using Taxi.Shared.Identity;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Dispatch;

/// <summary>A driver of a test, with the way from his place to the pickup point.</summary>
internal sealed class Worker(AppUser user, Guid account, Guid? vehicle, GeoPoint place)
{
    public AppUser User { get; } = user;

    public Guid Account { get; } = account;

    public Guid? Vehicle { get; } = vehicle;

    public GeoPoint Place { get; set; } = place;
}

/// <summary>
/// A server that looks for drivers. The test moves the clock, hands over the events and runs the rounds, so nothing
/// happens between two of its lines. The played route service answers the way that the test gave to each driver.
/// </summary>
internal sealed class SearchHost : IAsyncDisposable
{
    private readonly ConcurrentDictionary<string, (int Seconds, int Metres)?> _ways;
    private readonly List<Worker> _present = [];

    private SearchHost(TripHost trips, ConcurrentDictionary<string, (int Seconds, int Metres)?> ways, Guid vehicle) =>
        (Trips, _ways, Vehicle) = (trips, ways, vehicle);

    public TripHost Trips { get; }

    public TaxiHost Host => Trips.Host;

    public TestClock Clock => Trips.Clock;

    public DateTimeOffset Now => Clock.GetUtcNow();

    /// <summary>The vehicle of every driver who gets no other one. It has the service type of the trips.</summary>
    public Guid Vehicle { get; }

    /// <summary>The mode of the trips that <see cref="SearchAsync"/> makes.</summary>
    public DispatchMode Mode { get; set; } = DispatchMode.Broadcast;

    /// <summary>The questions for travel times that the route service got.</summary>
    public IReadOnlyList<string> Questions =>
        [.. Trips.Catalog.Maps.Routes.Questions.Where(question => question.StartsWith("/table/", StringComparison.Ordinal))];

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public static async Task<SearchHost> StartAsync(
        DispatchServer fixture, DispatchMode mode = DispatchMode.Broadcast, Action<IWebHostBuilder>? configure = null)
    {
        // The tests of a class share the database, and a round of one must find nothing of another.
        foreach (var sql in (string[])
            [
                "UPDATE dispatch.trip_offers SET result = 'Withdrawn', ended_at = sent_at, row_version = row_version + 1 WHERE result = 'Open' RETURNING 1",
                "UPDATE dispatch.searches SET outcome = 'Cancelled', ended_at = started_at WHERE ended_at IS NULL RETURNING 1",
                "DELETE FROM dispatch.driver_states RETURNING 1",
                "DELETE FROM tracking.location_pings RETURNING 1",
                "DELETE FROM trips.outbox_events RETURNING 1",
                "DELETE FROM dispatch.outbox_events RETURNING 1",
                "DELETE FROM identity.outbox_events RETURNING 1",
            ])
        {
            await fixture.Apps.QueryAsync<int>(sql);
        }

        var trips = await TripHost.StartAsync(fixture.Apps, builder =>
        {
            builder.ConfigureServices(services => services.Configure(EventHost.NoDelivery));
            configure?.Invoke(builder);
        });
        var ways = new ConcurrentDictionary<string, (int Seconds, int Metres)?>();
        var routes = trips.Catalog.Maps.Routes;
        var others = routes.Reply;
        routes.Reply = context => context.Features.GetRequiredFeature<IHttpRequestFeature>().RawTarget is var target
            && target.StartsWith("/table/v1/driving/", StringComparison.Ordinal)
                ? PlayedMapService.Body(HttpStatusCode.OK, TimesFor(target, ways))(context)
                : others(context);
        return new(trips, ways, await trips.AddVehicleAsync()) { Mode = mode };
    }

    /// <summary>A driver at a place so many metres north of the pickup point, who is ready for an offer.</summary>
    /// <param name="metres">As the crow flies.</param>
    /// <param name="seconds">The arrival time. Without one it is a tenth of the metres.</param>
    /// <param name="road">The metres on the roads. Without them they are the ones as the crow flies.</param>
    /// <param name="vehicle">Another vehicle than <see cref="Vehicle"/>.</param>
    /// <param name="signsIn">Whether he uses his app. Otherwise only his rows are there.</param>
    public async Task<Worker> DriverAsync(
        double metres, int? seconds = null, int? road = null, Guid? vehicle = null, bool signsIn = false, bool hasVehicle = true)
    {
        var worker = await AddAsync(metres, hasVehicle ? vehicle ?? Vehicle : null, signsIn);
        Lead(worker, seconds ?? (int)Math.Abs(metres / 10), road);
        await GoOnlineAsync(worker);
        await SendAsync(worker);
        _present.Add(worker);
        return worker;
    }

    /// <summary>A driver with an account and perhaps a vehicle, who is offline and sent no place.</summary>
    public async Task<Worker> AddAsync(double metres, Guid? vehicle = null, bool signsIn = false)
    {
        var user = signsIn ? await Trips.DriverAsync() : await Trips.NewDriverAsync();
        var account = await Trips.AccountOfAsync(user);
        if (vehicle is not null)
        {
            await SetVehicleAsync(account, vehicle);
        }

        return new(user, account, vehicle, TripHost.FromPickup(metres));
    }

    /// <summary>Says how long the way of a driver is. Null seconds mean that no road leads from his place.</summary>
    public void Lead(Worker driver, int? seconds, int? road = null) => _ways[Text(driver.Place)] =
        seconds is { } time ? (time, road ?? (int)Math.Round(driver.Place.MetresTo(EstimateHost.Pickup))) : null;

    /// <summary>Online by a row, or through his app when he is signed in.</summary>
    public async Task GoOnlineAsync(Worker driver)
    {
        if (driver.User.AccessToken.Length > 0)
        {
            Assert.Equal(HttpStatusCode.OK, (await driver.User.PostAsync("/driver/online", new { })).Status);
            return;
        }

        await Trips.QueryAsync<int>(
            $"""
            INSERT INTO dispatch.driver_states (driver_id, wish, wish_since, was_present, row_version)
            VALUES ('{driver.Account}', 'Online', '{Now:O}', false, 1) RETURNING 1
            """);
    }

    /// <summary>The app of a driver sends his place. He counts as present from now on in <see cref="AdvanceAsync"/>.</summary>
    public async Task SendAsync(Worker driver, TimeSpan age = default)
    {
        var received = await Host.Services.GetRequiredService<ILocationIngest>().ReceiveAsync(
            driver.Account, Now, [new() { MeasuredAt = Now - age, Place = driver.Place, AccuracyMetres = 5, IsMock = false }]);
        Assert.Equal(0, received.RefusedPoints);
    }

    /// <summary>He sends no place any more.</summary>
    public void FallSilent(Worker driver) => _present.Remove(driver);

    /// <summary>Moves the clock. Everybody who is present sends his place again.</summary>
    public async Task AdvanceAsync(double seconds)
    {
        Clock.Advance(TimeSpan.FromSeconds(seconds));
        foreach (var driver in _present)
        {
            await SendAsync(driver);
        }
    }

    public Task SetVehicleAsync(Guid driver, Guid? vehicle) => Trips.CallAsync<IDriverVehicles>(
        vehicles => vehicles.SetAsync(Actor.System, driver, vehicle, Cancellation));

    /// <summary>A trip that searches. Nobody has heard of it yet.</summary>
    public Task<Guid> RequestAsync(Guid? rider = null) =>
        TripRows.SearchAsync(Host, Now, serviceType: Trips.Type, rider: rider, fareRule: Trips.Rule, mode: Mode);

    /// <summary>A trip whose search has begun.</summary>
    public async Task<Guid> SearchAsync(Guid? rider = null)
    {
        var trip = await RequestAsync(rider);
        await DeliverAsync();
        return trip;
    }

    /// <summary>What the module Trips says of a trip that searches, or null.</summary>
    public Task<TripSearch?> FindAsync(Guid trip) =>
        Trips.Catalog.CallAsync<ITripDispatch, TripSearch?>(trips => trips.FindSearchAsync(trip, Cancellation));

    /// <summary>Hands over every event that waits, until none is left.</summary>
    public async Task DeliverAsync(params string[] modules)
    {
        var contexts = Host.Services.GetServices<ModuleContext>()
            .Where(context => (modules.Length == 0 ? [ModuleNames.Trips, ModuleNames.Identity, ModuleNames.Dispatch] : modules).Contains(context.Module))
            .ToList();
        var delivery = Host.Services.GetRequiredService<EventDelivery>();
        var found = true;
        while (found)
        {
            found = false;
            foreach (var context in contexts)
            {
                while (await delivery.HandleNextAsync(context.ContextType, Cancellation))
                {
                    found = true;
                }
            }
        }
    }

    /// <summary>One search with its newest state. A trip may have had more than one.</summary>
    public async Task<Search> SearchOfAsync(Guid trip) => (await SearchesOfAsync(trip))[^1];

    public Task<List<Search>> SearchesOfAsync(Guid trip) => Trips.Catalog.CallAsync<DispatchDbContext, List<Search>>(
        context => context.Searches.AsNoTracking().Where(search => search.TripId == trip).OrderBy(search => search.TripVersion).ToListAsync(Cancellation));

    /// <summary>Every offer of a trip, in the order in which they were sent.</summary>
    public Task<List<TripOffer>> OffersAsync(Guid trip) => Trips.Catalog.CallAsync<DispatchDbContext, List<TripOffer>>(
        context => context.TripOffers.AsNoTracking().Where(offer => offer.TripId == trip)
            .OrderBy(offer => offer.SentAt).ThenBy(offer => offer.Rank).ToListAsync(Cancellation));

    /// <summary>The offers of a trip as a text: which driver, and what became of the offer.</summary>
    public async Task<string> TellAsync(Guid trip, params Worker[] drivers) => string.Join(
        ", ",
        (await OffersAsync(trip)).Select(offer => $"{Array.FindIndex(drivers, driver => driver.Account == offer.DriverId) + 1} {offer.Result}"));

    /// <summary>The drivers of a trip who have an open offer of it, in their order.</summary>
    public async Task<IReadOnlyList<Guid>> AskedAsync(Guid trip) =>
        [.. (await OffersAsync(trip)).Where(offer => offer.IsOpen).Select(offer => offer.DriverId)];

    public ValueTask DisposeAsync() => Trips.DisposeAsync();

    /// <summary>The answer of the route service: the last place of the question is the arrival.</summary>
    private static string TimesFor(string target, ConcurrentDictionary<string, (int Seconds, int Metres)?> ways)
    {
        var places = target["/table/v1/driving/".Length..].Split('?')[0].Split(';')[..^1];
        var answers = places.Select(place => ways.GetValueOrDefault(place)).ToList();
        return JsonSerializer.Serialize(new
        {
            code = "Ok",
            durations = answers.Select(way => new double?[] { way?.Seconds }),
            distances = answers.Select(way => new double?[] { way?.Metres }),
        });
    }

    private static string Text(GeoPoint place) => string.Create(CultureInfo.InvariantCulture, $"{place.Lng:F6},{place.Lat:F6}");
}
