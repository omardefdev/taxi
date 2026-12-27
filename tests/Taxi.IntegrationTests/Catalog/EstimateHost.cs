using System.Net;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Admin.Application;
using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>
/// A server with a played route service, a service area of one square, and no service type yet. The places and
/// the amounts are invented.
/// </summary>
internal sealed class EstimateHost : IAsyncDisposable
{
    public const string Address = "/catalog/estimates";

    /// <summary>In the service area.</summary>
    public static readonly GeoPoint Pickup = new(33.05, 36.05);

    /// <summary>Outside the service area. A trip may end anywhere.</summary>
    public static readonly GeoPoint Dropoff = new(33.25, 36.05);

    private readonly IdentityServer _server;

    private EstimateHost(IdentityServer server, PlayedMaps maps, TaxiHost host) => (_server, Maps, Host) = (server, maps, host);

    public PlayedMaps Maps { get; }

    public TaxiHost Host { get; }

    public TestClock Clock => _server.Clock;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    /// <summary>A server on an empty catalog. The tests of one class share its database.</summary>
    /// <param name="server">The server of the class.</param>
    /// <param name="prepare">What happens to the host before its start, or null.</param>
    /// <param name="configure">What the host gets beside the played route service, or null.</param>
    public static async Task<EstimateHost> StartAsync(
        IdentityServer server, Action<TaxiHost>? prepare = null, Action<IWebHostBuilder>? configure = null)
    {
        foreach (var table in (string[])
            [
                "catalog.estimated_routes", "catalog.estimate_requests", "catalog.fare_rule_versions", "catalog.zones", "catalog.vehicles", "catalog.vehicle_types",
                "catalog.service_types", "admin.settings",
            ])
        {
            await server.QueryAsync<int>($"DELETE FROM {table} RETURNING 1");
        }

        var maps = await PlayedMaps.StartAsync();
        var host = new EstimateHost(server, maps, server.Start(builder =>
        {
            maps.AddTo(builder);
            configure?.Invoke(builder);
        }));
        prepare?.Invoke(host.Host);
        host.Answer(10_000, 960);
        await host.AddZoneAsync(CatalogCalls.ZoneForm(FareRuleTests.Square(33, 36), "المنطقة", "Area"));
        return host;
    }

    /// <summary>What the route service answers from now on.</summary>
    public void Answer(int metres, int seconds)
    {
        var answer = JsonNode.Parse(PlayedMapService.Text("route.json"))!;
        (answer["routes"]![0]!["distance"], answer["routes"]![0]!["duration"]) = (metres, seconds);
        Maps.Routes.Reply = PlayedMapService.Body(HttpStatusCode.OK, answer.ToJsonString());
    }

    public Task<Guid> AddTypeAsync(ServiceTypeForm? form = null) =>
        CallAsync<IServiceTypes, Guid>(types => types.AddAsync(Actor.System, form ?? CatalogCalls.TypeForm(), Cancellation));

    public Task<Guid> AddZoneAsync(ZoneForm form) => CallAsync<IZones, Guid>(zones => zones.AddAsync(Actor.System, form, Cancellation));

    /// <summary>The test rule of F-04 with a start.</summary>
    public async Task<Guid> PublishAsync(Guid type, DateTimeOffset start, Guid? zone = null, decimal flagFall = 100)
    {
        var form = CatalogCalls.RuleForm(type, zone, start, "A-1", flagFall);
        return await CallAsync<IFareRules, Guid>(async rules =>
        {
            var id = await rules.AddAsync(Actor.System, form, Cancellation);
            await rules.PublishAsync(Actor.System, id, "A-1", 1, Cancellation);
            return id;
        });
    }

    /// <summary>The test rule of F-04, in force now. A version starts in the future, so the time goes on.</summary>
    public async Task<Guid> AddRuleAsync(Guid type, Guid? zone = null, decimal flagFall = 100)
    {
        var id = await PublishAsync(type, NextMinute(), zone, flagFall);
        Clock.Advance(TimeSpan.FromMinutes(1));
        return id;
    }

    /// <summary>A whole minute that is less than a minute away.</summary>
    public DateTimeOffset NextMinute()
    {
        var now = Clock.GetUtcNow();
        return now.AddTicks(TimeSpan.TicksPerMinute - (now.UtcTicks % TimeSpan.TicksPerMinute));
    }

    public async Task<AppUser> RiderAsync(string language = "ar")
    {
        var rider = _server.Rider(language: language);
        rider.Host = Host;
        return await rider.EnterAsync();
    }

    public async Task<AppUser> DriverAsync()
    {
        var driver = await _server.DriverAsync();
        driver.Host = Host;
        return await driver.EnterAsync();
    }

    /// <summary>Somebody with the app of a rider who has not signed in.</summary>
    public AppUser Stranger()
    {
        var stranger = _server.Rider();
        stranger.Host = Host;
        return stranger;
    }

    public static Task<Answer> AskAsync(AppUser rider, GeoPoint? pickup = null, GeoPoint? dropoff = null) =>
        rider.PostAsync(Address, new { pickup = pickup ?? Pickup, dropoff = dropoff ?? Dropoff });

    /// <summary>The estimates of a good answer, as identifier, service type and amount.</summary>
    public static async Task<IReadOnlyList<(Guid Id, Guid Type, string Fare)>> EstimateAsync(AppUser rider, GeoPoint? pickup = null, GeoPoint? dropoff = null)
    {
        var answer = await AskAsync(rider, pickup, dropoff);
        Assert.True(answer.Status == HttpStatusCode.OK, answer.Text);
        return
        [
            .. answer.Json.GetProperty("items").EnumerateArray().Select(item => (
                item.GetProperty("id").GetGuid(),
                item.GetProperty("serviceTypeId").GetGuid(),
                $"{item.GetProperty("fare").GetProperty("amount").GetString()} {item.GetProperty("fare").GetProperty("currency").GetString()}")),
        ];
    }

    /// <summary>What the module Trips will ask: the estimate, or the code of the refusal.</summary>
    public async Task<(Estimate? Estimate, string Refusal)> ReadAsync(AppUser rider, Guid id)
    {
        var account = await _server.AccountOfAsync(rider);
        try
        {
            return (await CallAsync<IEstimates, Estimate>(estimates => estimates.GetAsync(account, id, Cancellation)), "");
        }
        catch (AppException refusal)
        {
            return (null, refusal.Error.Code);
        }
    }

    public Task ChangeSettingAsync(string key, string value) => CallAsync<SettingService, bool>(async settings =>
    {
        await settings.ChangeAsync(new(key, "global", value, 0), Cancellation);
        return true;
    });

    public async Task<T> CallAsync<TService, T>(Func<TService, Task<T>> call)
        where TService : notnull
    {
        await using var scope = Host.Services.CreateAsyncScope();
        return await call(scope.ServiceProvider.GetRequiredService<TService>());
    }

    /// <summary>How many rows a table of the catalog has.</summary>
    public async Task<long> CountAsync(string table) => Assert.Single(await _server.QueryAsync<long>($"SELECT count(*) FROM catalog.{table}"));

    public async ValueTask DisposeAsync()
    {
        await Host.DisposeAsync();
        await Maps.DisposeAsync();
    }
}
