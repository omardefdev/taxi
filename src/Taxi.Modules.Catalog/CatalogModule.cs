using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Modules.Catalog.Api;
using Taxi.Modules.Catalog.Application;
using Taxi.Modules.Catalog.Application.Estimates;
using Taxi.Modules.Catalog.Application.Fares;
using Taxi.Modules.Catalog.Application.Places;
using Taxi.Modules.Catalog.Application.Records;
using Taxi.Modules.Catalog.Application.Search;
using Taxi.Modules.Catalog.Infrastructure;
using Taxi.Modules.Catalog.Infrastructure.Estimates;
using Taxi.Modules.Catalog.Infrastructure.Fares;
using Taxi.Modules.Catalog.Infrastructure.Maps;
using Taxi.Modules.Catalog.Infrastructure.Records;
using Taxi.Persistence;
using Taxi.Shared;
using Taxi.Shared.Catalog;
using Taxi.Shared.Maps;
using Taxi.Shared.Settings;

namespace Taxi.Modules.Catalog;

/// <summary>
/// Service types, vehicles, zones, the places table, the routes and the search on the map, fare rules,
/// the fare estimate and the final fare.
/// </summary>
public sealed class CatalogModule : IModule
{
    /// <inheritdoc />
    public string Name => ModuleNames.Catalog;

    /// <inheritdoc />
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<CatalogDbContext>(Name);
        services.AddSettings(CatalogSettings.All);

        MapServices.AddTo(services);
        services.AddSingleton<IRoutes, RouteService>();
        services.AddSingleton<IMapSearch, SearchService>();

        services.AddScoped<IPlaceStore, PlaceStore>();
        services.AddSingleton<IPlaceMemory, PlaceMemory>();
        services.AddScoped<IPlaces, PlaceService>();
        services.AddScoped<PlaceSearch>();

        services.AddScoped<RecordChanges>();
        services.AddScoped<IServiceTypeStore, ServiceTypeStore>();
        services.AddScoped<IServiceTypes, ServiceTypeService>();
        services.AddScoped<IVehicleTypeStore, VehicleTypeStore>();
        services.AddScoped<IVehicleTypes, VehicleTypeService>();
        services.AddScoped<IVehicleStore, VehicleStore>();
        services.AddScoped<IVehicles, VehicleService>();
        services.AddScoped<IZoneStore, ZoneStore>();
        services.AddScoped<IZones, ZoneService>();
        services.AddSingleton<IAreaMemory, AreaMemory>();
        services.AddScoped<IServiceArea, ServiceArea>();

        services.AddScoped<IFareRuleStore, FareRuleStore>();
        services.AddScoped<IFareRules, FareRuleService>();
        services.AddScoped<IFareRulesInForce, FareRulesInForce>();
        services.AddScoped<IFares, FareService>();
        services.AddScoped<OverlapRule>();
        services.AddScoped<ICatalogUse, FareRuleUse>();

        services.AddScoped<IEstimateStore, EstimateStore>();
        services.AddScoped<EstimateService>();
        services.AddScoped<IEstimates>(provider => provider.GetRequiredService<EstimateService>());
        services.AddScoped<EstimateRemoval>();
        services.AddOptions<EstimateRemovalOptions>();
        services.AddHostedService<EstimateRemover>();
    }

    /// <inheritdoc />
    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapMaps();
        endpoints.MapEstimates();
    }
}
