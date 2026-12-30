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
using Taxi.Modules.Trips.Application;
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

/// <summary>What a test does in the middle of a call of the dispatch to the module Trips, which goes on after it.</summary>
internal sealed class TripHooks
{
    /// <summary>Before the dispatch learns whether a trip searches.</summary>
    public Func<Guid, Task>? BeforeFind { get; set; }

    /// <summary>After the checks of an acceptance, and before the trip decides.</summary>
    public Func<Guid, Task>? BeforeAccept { get; set; }

    /// <summary>After the trip has its driver, and before the dispatch notes it.</summary>
    public Func<Guid, Task>? AfterAccept { get; set; }

    /// <summary>What the trip answers to an acceptance, in place of its own answer.</summary>
    public AcceptOutcome? Answer { get; set; }

    /// <summary>After the trip ended without a driver, and before the dispatch notes it.</summary>
    public Func<Guid, Task>? AfterEnd { get; set; }
}

/// <summary>The real answers of the module Trips, with the hooks of a test between them.</summary>
internal sealed class HookedTrips(TripDispatch trips, TripHooks hooks) : ITripDispatch
{
    public async Task<TripSearch?> FindSearchAsync(Guid tripId, CancellationToken cancellationToken)
    {
        await (hooks.BeforeFind?.Invoke(tripId) ?? Task.CompletedTask);
        return await trips.FindSearchAsync(tripId, cancellationToken);
    }

    public async Task<AcceptOutcome> AcceptAsync(Guid tripId, Guid driverId, Guid vehicleId, CancellationToken cancellationToken)
    {
        await (hooks.BeforeAccept?.Invoke(tripId) ?? Task.CompletedTask);
        var outcome = await trips.AcceptAsync(tripId, driverId, vehicleId, cancellationToken);
        await (hooks.AfterAccept?.Invoke(tripId) ?? Task.CompletedTask);
        return hooks.Answer ?? outcome;
    }

    public async Task<EndSearchOutcome> EndSearchAsync(Guid tripId, CancellationToken cancellationToken)
    {
        var outcome = await trips.EndSearchAsync(tripId, cancellationToken);
        await (hooks.AfterEnd?.Invoke(tripId) ?? Task.CompletedTask);
        return outcome;
    }
}

/// <summary>
/// A server that looks for drivers. The test moves the clock, hands over the events and runs the rounds, so nothing
/// happens between two of its lines. The played route service answers the way that the test gave to each driver.
/// </summary>
internal sealed class SearchHost : IAsyncDisposable
{
    private readonly ConcurrentDictionary<string, (int Seconds, int Metres)?> _ways;
    private readonly List<Worker> _present = [];
    private readonly DispatchServer _fixture;
    private readonly Action<IWebHostBuilder>? _configure;

    private SearchHost(
        DispatchServer fixture, TripHost trips, TripHooks hooks, ConcurrentDictionary<string, (int Seconds, int Metres)?> ways, Guid vehicle,
        Action<IWebHostBuilder>? configure) =>
        (_fixture, Trips, Hooks, _ways, Vehicle, _configure) = (fixture, trips, hooks, ways, vehicle, configure);

    public TripHost Trips { get; }

    public TaxiHost Host => Trips.Host;

    public TestClock Clock => Trips.Clock;

    public DateTimeOffset Now => Clock.GetUtcNow();

    /// <summary>The vehicle of every driver who gets no other one. It has the service type of the trips.</summary>
    public Guid Vehicle { get; }

    /// <summary>The mode of the trips that <see cref="SearchAsync"/> makes.</summary>
    public DispatchMode Mode { get; set; } = DispatchMode.Broadcast;

    public TripHooks Hooks { get; }

    /// <summary>
    /// What happens once while a round asks the route service: after it chose who may get an offer, and before it sends one.
    /// The round waits for it by the clock of the test. By real time it would go on without the travel times after 3 seconds,
    /// and on a busy computer that comes before the end of what happens here.
    /// </summary>
    public Func<Task>? WhileAsking
    {
        get;
        set
        {
            field = value;
            Clock.MovesPauses = value is not null;
        }
    }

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

        var hooks = new TripHooks();
        var trips = await TripHost.StartAsync(fixture.Apps, builder =>
        {
            Prepare(builder, hooks);
            configure?.Invoke(builder);
        });
        var ways = new ConcurrentDictionary<string, (int Seconds, int Metres)?>();
        var host = new SearchHost(fixture, trips, hooks, ways, await trips.AddVehicleAsync(), configure) { Mode = mode };
        var routes = trips.Catalog.Maps.Routes;
        var others = routes.Reply;
        routes.Reply = async context =>
        {
            var target = context.Features.GetRequiredFeature<IHttpRequestFeature>().RawTarget;
            if (!target.StartsWith("/table/v1/driving/", StringComparison.Ordinal))
            {
                await others(context);
                return;
            }

            if (host.WhileAsking is { } act)
            {
                host.WhileAsking = null;
                await act();
            }

            await PlayedMapService.Body(HttpStatusCode.OK, TimesFor(target, ways))(context);
        };
        return host;
    }

    /// <summary>Another server on the same database, with the same clock and the same maps.</summary>
    public TaxiHost StartAnother(Action<IWebHostBuilder>? configure = null) => _fixture.Apps.Start(builder =>
    {
        builder.ConfigureServices(services =>
            services.Remove(services.Single(service => service.ImplementationInstance == _fixture.Apps.Trips)));
        Trips.Catalog.Maps.AddTo(builder);
        Prepare(builder, Hooks);
        _configure?.Invoke(builder);
        configure?.Invoke(builder);
    });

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

    /// <summary>A trip that searches since so many seconds. Nobody has heard of it yet.</summary>
    public Task<Guid> RequestAsync(Guid? rider = null, int since = 0) =>
        TripRows.SearchAsync(Host, Now.AddSeconds(-since), serviceType: Trips.Type, rider: rider, fareRule: Trips.Rule, mode: Mode);

    /// <summary>A trip whose search has begun.</summary>
    public async Task<Guid> SearchAsync(Guid? rider = null, int since = 0)
    {
        var trip = await RequestAsync(rider, since);
        await DeliverAsync();
        return trip;
    }

    /// <summary>What the module Trips says of a trip that searches, or null.</summary>
    public Task<TripSearch?> FindAsync(Guid trip) =>
        Trips.Catalog.CallAsync<ITripDispatch, TripSearch?>(trips => trips.FindSearchAsync(trip, Cancellation));

    /// <summary>Every event of a trip comes once more, and the inbox has forgotten that it came before.</summary>
    public async Task RepeatEventsAsync(Guid trip)
    {
        await Trips.QueryAsync<int>("DELETE FROM dispatch.inbox_events RETURNING 1");
        await Trips.QueryAsync<int>(
            $"UPDATE trips.outbox_events SET handled_at = NULL, completed_handlers = ARRAY[]::text[] WHERE ordering_key = '{trip}' RETURNING 1");
        await DeliverAsync();
        Assert.Equal([0L], await Trips.QueryAsync<long>("SELECT count(*) FROM trips.outbox_events WHERE handled_at IS NULL"));
    }

    /// <summary>Hands over every event that waits, until none is left.</summary>
    public Task DeliverAsync(params string[] modules) => DeliverInAsync(Host, modules);

    /// <summary>Hands them over in this server, which gets the signals of their handlers.</summary>
    public static async Task DeliverInAsync(TaxiHost host, params string[] modules)
    {
        var contexts = host.Services.GetServices<ModuleContext>()
            .Where(context => (modules.Length == 0 ? [ModuleNames.Trips, ModuleNames.Identity, ModuleNames.Dispatch] : modules).Contains(context.Module))
            .ToList();
        var delivery = host.Services.GetRequiredService<EventDelivery>();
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

    /// <summary>One round, as a server runs it every second.</summary>
    public Task RoundAsync(TaxiHost? host = null) => CallAsync<SearchRound>(round => round.RunAsync(Cancellation), host);

    /// <summary>Goes on second by second, with a round and the events of each second.</summary>
    public async Task GoOnAsync(int seconds)
    {
        for (var second = 0; second < seconds; second++)
        {
            await AdvanceAsync(1);
            await RoundAsync();
            await DeliverAsync();
        }
    }

    public async Task CallAsync<TService>(Func<TService, Task> call, TaxiHost? host = null)
        where TService : notnull
    {
        await using var scope = (host ?? Host).Services.CreateAsyncScope();
        await call(scope.ServiceProvider.GetRequiredService<TService>());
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

    /// <summary>What the channel was given for a driver: the type of each message, and the result in it.</summary>
    public async Task<IReadOnlyList<string>> MessagesAsync(Worker driver) => await Trips.QueryAsync<string>(
        $"""
        SELECT concat_ws(' ', body ->> 'type', body -> 'data' ->> 'result') FROM dispatch.outbox_events
        WHERE type = 'dispatch.realtime_message.sent.v1' AND body ->> 'type' LIKE 'Offer%' AND body ->> 'group' LIKE '%{driver.Account}%'
        ORDER BY occurred_at, sequence
        """);

    /// <summary>The drivers of a trip who have an open offer of it, in their order.</summary>
    public async Task<IReadOnlyList<Guid>> AskedAsync(Guid trip) =>
        [.. (await OffersAsync(trip)).Where(offer => offer.IsOpen).Select(offer => offer.DriverId)];

    public ValueTask DisposeAsync() => Trips.DisposeAsync();

    private static void Prepare(IWebHostBuilder builder, TripHooks hooks) => builder.ConfigureServices(services =>
    {
        services.Configure(EventHost.NoDelivery);
        services.AddScoped<TripDispatch>();
        services.AddScoped<ITripDispatch>(provider => new HookedTrips(provider.GetRequiredService<TripDispatch>(), hooks));
    });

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
