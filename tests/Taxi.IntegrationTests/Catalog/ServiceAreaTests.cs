using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Staff;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Catalog.Application;
using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;
using Taxi.Shared.Settings;
using Taxi.Shared.Staff;
using static Taxi.IntegrationTests.Catalog.CatalogCalls;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>AC-14-i: the service area, and the first view that the apps get. Every test begins without a zone.</summary>
public sealed class ServiceAreaTests(StaffServer server) : IClassFixture<StaffServer>, IAsyncLifetime
{
    private static readonly GeoPoint OfTheConfiguration = new(33.5138, 36.2765);
    private static readonly GeoPoint Inside = new(36.2, 37.15);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await server.ExecuteAsync("DELETE FROM catalog.zones");
        await RequireAsync(isRequired: true);
        // The copy of the middle is old then.
        server.Clock.Advance(TimeSpan.FromMinutes(1));
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task A_point_is_served_as_the_setting_and_the_zones_say()
    {
        GeoPoint outside = new(36.4, 37.15);

        // On, and no zone at all.
        Assert.Equal((false, true), (await IsServedAsync(Inside), await IsClosedAsync()));
        var id = await server.AddAsync(ZoneForm(Square(36.2, 37.15), isActive: false));
        Assert.Equal((false, true), (await IsServedAsync(Inside), await IsClosedAsync()));
        // On, with an active zone.
        await server.CallAsync<IZones>(zones => zones.SwitchAsync(Actor.System, id, isActive: true, 1, Cancellation));
        Assert.Equal((true, false, false), (await IsServedAsync(Inside), await IsServedAsync(outside), await IsClosedAsync()));
        // Off, whatever the zones are.
        await RequireAsync(isRequired: false);
        Assert.Equal((true, true, false), (await IsServedAsync(Inside), await IsServedAsync(outside), await IsClosedAsync()));
        await server.CallAsync<IZones>(zones => zones.RemoveAsync(Actor.System, id, 2, Cancellation));
        Assert.Equal((true, false), (await IsServedAsync(Inside), await IsClosedAsync()));
    }

    [Fact]
    public async Task The_first_view_of_both_apps_is_the_middle_of_the_active_zones()
    {
        Assert.Equal((OfTheConfiguration, 11.5), await FirstViewAsync("rider"));

        var id = await server.AddAsync(ZoneForm(Square(36.2, 37.15)));
        var (place, zoom) = await FirstViewAsync("rider");
        Assert.InRange(place.MetresTo(Inside), 0, 20);
        Assert.Equal((place, 11.5), await FirstViewAsync("driver"));
        Assert.Equal(11.5, zoom);

        // One as large, a degree to the east.
        await server.AddAsync(ZoneForm(Square(36.2, 38.15)));
        Assert.InRange((await FirstViewAsync("driver")).Place.MetresTo(new(36.2, 37.65)), 0, 250);
        // One that is switched off counts for nothing.
        await server.AddAsync(ZoneForm(Square(33, 36), isActive: false));
        Assert.InRange((await FirstViewAsync("driver")).Place.MetresTo(new(36.2, 37.65)), 0, 250);
        await server.CallAsync<IZones>(zones => zones.SwitchAsync(Actor.System, id, isActive: false, 1, Cancellation));
        Assert.InRange((await FirstViewAsync("driver")).Place.MetresTo(new(36.2, 38.15)), 0, 20);
    }

    [Fact]
    public async Task A_change_of_another_server_shows_within_one_minute()
    {
        await using var other = server.Start();
        Assert.Equal(OfTheConfiguration, (await FirstViewAsync("rider")).Place);

        await server.CallAsync<IZones, Guid>(zones => zones.AddAsync(Actor.System, ZoneForm(Square(36.2, 37.15)), Cancellation), other);
        // This server has not heard of it, and its copy is still young.
        server.Clock.Advance(TimeSpan.FromSeconds(20));
        Assert.Equal(OfTheConfiguration, (await FirstViewAsync("rider")).Place);

        server.Clock.Advance(TimeSpan.FromSeconds(39));
        Assert.InRange((await FirstViewAsync("rider")).Place.MetresTo(Inside), 0, 20);
    }

    [Fact]
    public async Task While_the_zones_cannot_be_read_the_last_middle_stays_in_use()
    {
        await server.AddAsync(ZoneForm(Square(36.2, 37.15)));
        var (place, _) = await FirstViewAsync("rider");
        await using var fresh = server.Start();
        await FirstViewAsync("rider", fresh);
        await server.QueryAsync<int>("ALTER TABLE catalog.zones RENAME TO zones_away");
        try
        {
            server.Clock.Advance(TimeSpan.FromMinutes(1));
            Assert.Equal(place, (await FirstViewAsync("rider")).Place);

            // A server that never read them opens the map at the view of the configuration.
            await using var late = server.Start();
            Assert.Equal(OfTheConfiguration, (await FirstViewAsync("rider", late)).Place);
        }
        finally
        {
            await server.QueryAsync<int>("ALTER TABLE catalog.zones_away RENAME TO zones");
        }
    }

    private static GeoPoint[] Square(double lat, double lng) =>
        [new(lat - 0.02, lng - 0.02), new(lat - 0.02, lng + 0.02), new(lat + 0.02, lng + 0.02), new(lat + 0.02, lng - 0.02)];

    private Task<bool> IsServedAsync(GeoPoint point) => server.CallAsync<IServiceArea, bool>(area => area.IsServedAsync(point, Cancellation));

    private Task<bool> IsClosedAsync() => server.CallAsync<IServiceArea, bool>(area => area.IsClosedAsync(Cancellation));

    /// <summary>Changes the setting as a page of the panel will, and as the command does today.</summary>
    private Task RequireAsync(bool isRequired) => server.ChangeSettingAsync(CatalogSettings.ServiceAreaRequired, isRequired ? "on" : "off");

    private async Task<(GeoPoint Place, double Zoom)> FirstViewAsync(string app, TaxiHost? host = null)
    {
        using var client = (host ?? server.Host).CreateClient();
        var answer = await client.AskAsync("/api/v1/public/app-config", ("X-App", app), ("X-App-Version", "1.0.0"), ("X-App-Platform", "android"));
        var map = answer.Json.GetProperty("map");
        return (map.GetProperty("firstPlace").Deserialize<GeoPoint>()!, map.GetProperty("firstZoom").GetDouble());
    }
}
