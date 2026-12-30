using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.IntegrationTests.Tracking;
using Taxi.Modules.Admin.Application;
using Taxi.Modules.Trips.Application;
using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Trips;

/// <summary>
/// A server with one service type that has the test rule of F-04, and a route of 10 kilometres and 16 minutes, so
/// that every estimate is 380. The module Trips answers for the open trips, as on a server without a test.
/// </summary>
internal sealed class TripHost : IAsyncDisposable
{
    public const string Address = "/trips";

    private readonly IdentityServer _server;

    private TripHost(IdentityServer server, EstimateHost catalog, ChosenDigits digits, Guid type, Guid rule) =>
        (_server, Catalog, Digits, Type, Rule) = (server, catalog, digits, type, rule);

    public EstimateHost Catalog { get; }

    public TaxiHost Host => Catalog.Host;

    public TestClock Clock => Catalog.Clock;

    /// <summary>Where the digits of the trip codes come from.</summary>
    public ChosenDigits Digits { get; }

    /// <summary>The service type of every trip.</summary>
    public Guid Type { get; }

    /// <summary>The version of the fare rule that is in force.</summary>
    public Guid Rule { get; }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    /// <param name="server">The server of the class.</param>
    /// <param name="configure">What the host gets beside the played route service, or null.</param>
    /// <param name="prepare">What happens to the host before its start, or null.</param>
    public static async Task<TripHost> StartAsync(
        IdentityServer server, Action<IWebHostBuilder>? configure = null, Action<TaxiHost>? prepare = null)
    {
        var digits = new ChosenDigits();
        var catalog = await EstimateHost.StartAsync(server, prepare, builder =>
        {
            builder.ConfigureServices(services => services.AddSingleton<ICodeDigits>(digits));
            builder.ConfigureServices(services => services.Remove(services.Single(service => service.ImplementationInstance == server.Trips)));
            configure?.Invoke(builder);
        });
        var type = await catalog.AddTypeAsync(CatalogCalls.TypeForm("اقتصادي", "Economy", mode: DispatchMode.Sequential));
        return new(server, catalog, digits, type, await catalog.AddRuleAsync(type));
    }

    public Task<AppUser> RiderAsync(string language = "ar") => Catalog.RiderAsync(language);

    public Task<AppUser> DriverAsync() => Catalog.DriverAsync();

    /// <summary>A driver who has an account and has not signed in.</summary>
    public async Task<AppUser> NewDriverAsync()
    {
        var driver = await _server.DriverAsync();
        driver.Host = Host;
        return driver;
    }

    public Task<Guid> AccountOfAsync(AppUser user) => _server.AccountOfAsync(user);

    /// <summary>An estimate of the service type, for the usual two places.</summary>
    public async Task<Guid> EstimateAsync(AppUser rider) => (await EstimateHost.EstimateAsync(rider)).Single(item => item.Type == Type).Id;

    public static Task<Answer> RequestAsync(AppUser rider, Guid estimate, Guid? key = null) =>
        rider.PostOnceAsync(Address, key ?? Guid.NewGuid(), new { estimateId = estimate, paymentMethod = "Cash" });

    /// <summary>A trip that searches, as its rider got it.</summary>
    public async Task<Guid> SearchAsync(AppUser rider)
    {
        var answer = await RequestAsync(rider, await EstimateAsync(rider));
        Assert.True(answer.Status == HttpStatusCode.Created, answer.Text);
        return answer.Json.GetProperty("id").GetGuid();
    }

    /// <summary>A driver takes a trip as the dispatch of PLAN-18 will let him.</summary>
    public Task<AcceptOutcome> AcceptAsync(Guid trip, Guid driver, Guid vehicle) =>
        Catalog.CallAsync<ITripDispatch, AcceptOutcome>(dispatch => dispatch.AcceptAsync(trip, driver, vehicle, Cancellation));

    public Task GiveBackAsync(Guid trip, Guid driver) => TripRows.TakeAsync(Host, trip, new GiveBackAct
    {
        Actor = TripActor.Driver(driver),
        At = Clock.GetUtcNow(),
        Reason = CancellationReason.DriverVehicleProblem,
    });

    /// <summary>The code of a trip, as its rider hears it. Null when the trip has none that can be read.</summary>
    public async Task<string?> FindCodeAsync(Guid trip)
    {
        var held = await TripRows.ReadAsync(Host, trip);
        return (await Catalog.CallAsync<ITripCodes, OpenCode?>(codes => codes.FindAsync(held, Cancellation)))?.Digits;
    }

    public async Task<string> CodeOfAsync(Guid trip) => Assert.IsType<string>(await FindCodeAsync(trip));

    /// <summary>The app of a driver sends one point.</summary>
    /// <param name="driver">The driver.</param>
    /// <param name="place">The place.</param>
    /// <param name="age">How long the phone kept the point.</param>
    /// <param name="isMock">Whether the phone calls it a mock location.</param>
    public async Task SendPlaceAsync(AppUser driver, GeoPoint place, TimeSpan age = default, bool isMock = false)
    {
        var now = Clock.GetUtcNow();
        var point = Points.Point(now - age);
        point["place"] = new JsonObject { ["lat"] = place.Lat, ["lng"] = place.Lng };
        point["isMock"] = isMock;
        Assert.Equal("1 0", await driver.SendAndCountAsync(Points.BatchOf(now, [point])));
    }

    /// <summary>
    /// The app of a driver sends the points of a drive in one batch: from the pickup point to the north, with one more point
    /// than steps, and the last one now.
    /// </summary>
    public async Task DriveAsync(AppUser driver, double metres = 10_000, int steps = 180, int secondsApart = 5)
    {
        var now = Clock.GetUtcNow();
        var points = Enumerable.Range(0, steps + 1).Select(step =>
        {
            var place = FromPickup(metres * step / steps);
            var point = Points.Point(now.AddSeconds((step - steps) * secondsApart));
            point["place"] = new JsonObject { ["lat"] = place.Lat, ["lng"] = place.Lng };
            return point;
        });
        Assert.Equal($"{steps + 1} 0", await driver.SendAndCountAsync(Points.BatchOf(now, points)));
    }

    /// <summary>A place so many metres north of the pickup point.</summary>
    public static GeoPoint FromPickup(double metres) =>
        new(EstimateHost.Pickup.Lat + (metres / 111_195.08), EstimateHost.Pickup.Lng);

    /// <summary>A step of a party by its path.</summary>
    public static Task<Answer> StepAsync(AppUser user, Guid trip, string step, object? body = null) =>
        user.PostAsync($"{Address}/{trip}/{step}", body ?? new { });

    /// <summary>A vehicle of the service type.
    public async Task<Guid> AddVehicleAsync(string? arabic = null, string? english = null, string? mark = null)
    {
        var type = await Catalog.CallAsync<IVehicleTypes, Guid>(types => types.AddAsync(
            Actor.System, CatalogCalls.SeatsForm(arabic: arabic, english: english), Cancellation));
        return await Catalog.CallAsync<IVehicles, Guid>(vehicles => vehicles.AddAsync(
            Actor.System, CatalogCalls.VehicleForm(type, Type, mark: mark), Cancellation));
    }

    /// <summary>
    /// Leads a trip to a state by the one function, without the paths. An end state before the ride is a
    /// cancellation by staff.
    /// </summary>
    public async Task<Trip> MoveAsync(Guid trip, TripState target, Guid driver)
    {
        var actor = TripActor.Driver(driver);
        while (await TripRows.ReadAsync(Host, trip) is var now && now.State != target)
        {
            var at = Clock.GetUtcNow();
            await TripRows.TakeAsync(Host, trip, (target, now.State) switch
            {
                (_, TripState.Requested) => new StartSearchAct { Actor = TripActor.Rider(now.RiderId), At = at },
                (TripState.Cancelled, _) => new CancelAct { Actor = TripActor.Staff(Guid.NewGuid()), At = at, Reason = CancellationReason.AdminSafety },
                (TripState.NoDriverFound, _) => new EndSearchAct { Actor = TripActor.System, At = at },
                (_, TripState.Searching) => TripRows.Accept(driver, at),
                (_, TripState.Accepted) => new ArriveAct { Actor = actor, At = at, Place = now.Pickup },
                (_, TripState.Arrived) => new StartAct { Actor = actor, At = at, IsCodeRight = true },
                (_, TripState.InProgress) => TripRows.End(actor, at),
                (_, TripState.AwaitingPayment) => new CompleteAct { Actor = actor, At = at, Cash = new(new(380, "SYP")) },
                _ => throw new InvalidOperationException($"No way leads from {now.State} to {target}."),
            });
        }

        return await TripRows.ReadAsync(Host, trip);
    }

    /// <summary>Moves the clock. An access token lives for minutes, so the apps of these people get a new one.</summary>
    public async Task AdvanceAsync(TimeSpan time, params AppUser[] users)
    {
        Clock.Advance(time);
        foreach (var user in users)
        {
            var answer = await user.RefreshAsync();
            Assert.True(answer.Status == HttpStatusCode.OK, answer.Text);
        }
    }

    public Task SetAsync(string key, string value) => Host.SetAsync(key, value);

    public async Task SwitchTypeAsync(bool isActive)
    {
        var version = Assert.Single(await QueryAsync<long>($"SELECT row_version FROM catalog.service_types WHERE id = '{Type}'"));
        await CallAsync<IServiceTypes>(types => types.SwitchAsync(Actor.System, Type, isActive, version, Cancellation));
    }

    /// <summary>Switches the one zone of the service area on or off.</summary>
    public async Task SwitchZoneAsync(bool isActive)
    {
        var zone = Assert.Single(await QueryAsync<Guid>("SELECT id FROM catalog.zones"));
        var version = Assert.Single(await QueryAsync<long>("SELECT row_version FROM catalog.zones"));
        await CallAsync<IZones>(zones => zones.SwitchAsync(Actor.System, zone, isActive, version, Cancellation));
    }

    public Task CallAsync<TService>(Func<TService, Task> call)
        where TService : notnull => Catalog.CallAsync<TService, bool>(async service =>
        {
            await call(service);
            return true;
        });

    /// <summary>What a service refuses, as <see cref="CatalogCalls"/> writes it. Empty when the call worked.</summary>
    public Task<string> RefusalAsync<TService>(Func<TService, Task> call)
        where TService : notnull => CatalogCalls.RefusalAsync(() => CallAsync(call));

    public Task<List<T>> QueryAsync<T>(string sql) => _server.QueryAsync<T>(sql);

    /// <summary>So many trips of a rider.</summary>
    public async Task<long> CountAsync(AppUser rider) =>
        Assert.Single(await QueryAsync<long>($"SELECT count(*) FROM trips.trips WHERE rider_id = '{await AccountOfAsync(rider)}'"));

    /// <summary>The bodies of the events of a trip with this name, in their order.</summary>
    public async Task<IReadOnlyList<JsonElement>> EventsAsync(Guid trip, string name) =>
        [.. (await QueryAsync<string>(
                $"SELECT body::text FROM trips.outbox_events WHERE ordering_key = '{trip}' AND type = 'trips.trip.{name}.v1' ORDER BY sequence"))
            .Select(body => JsonDocument.Parse(body).RootElement)];

    public ValueTask DisposeAsync() => Catalog.DisposeAsync();
}
