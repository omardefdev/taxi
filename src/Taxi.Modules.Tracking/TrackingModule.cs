using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Modules.Tracking.Api;
using Taxi.Modules.Tracking.Application;
using Taxi.Modules.Tracking.Infrastructure;
using Taxi.Persistence;
using Taxi.Shared;
using Taxi.Shared.Realtime;
using Taxi.Shared.Settings;
using Taxi.Shared.Tracking;

namespace Taxi.Modules.Tracking;

/// <summary>Received locations, the last location of each driver, the archive of tracks and the live map.</summary>
public sealed class TrackingModule : IModule
{
    /// <inheritdoc />
    public string Name => ModuleNames.Tracking;

    /// <inheritdoc />
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<TrackingDbContext>(Name);
        services.AddSettings(TrackingSettings.All);
        services.AddSettingOrders(TrackingSettings.Orders);
        services.AddScoped<ILocationStore, LocationStore>();
        services.AddScoped<ITraceStore, TraceStore>();
        services.AddScoped<IDriverTraces, TraceMeasurement>();
        services.AddScoped<IPointMonths, PointMonths>();
        services.AddScoped<MonthsAhead>();
        services.AddOptions<MonthWatchOptions>();
        services.AddHostedService<MonthWatch>();
        services.AddScoped<ICompactionStore, CompactionStore>();
        services.AddScoped<Compaction>();
        services.AddOptions<CompactionWatchOptions>();
        services.AddHostedService<CompactionWatch>();
        services.AddSingleton<LocationWriter>();
        services.AddHostedService(provider => provider.GetRequiredService<LocationWriter>());
        services.AddSingleton<ILocationIngest, LocationIngest>();
        services.AddScoped<ILocationReports, LocationReports>();
        services.AddSingleton<INewestPoints, NewestPoints>();
        services.AddSingleton<RiderNews>();
        services.AddRealtimeEvent<DriverLocationUpdated>();
        services.AddScoped<DriverPlaces>();
        services.AddScoped<IDriverPlaces>(provider => provider.GetRequiredService<DriverPlaces>());
        services.AddScoped<IDriverLocator>(provider => provider.GetRequiredService<DriverPlaces>());
        services.AddScoped<IDriverPresence>(provider => provider.GetRequiredService<DriverPlaces>());
    }

    /// <inheritdoc />
    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapLocations();
}
