using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Modules.Admin.Api;
using Taxi.Modules.Admin.Api.Panel;
using Taxi.Modules.Admin.Application;
using Taxi.Modules.Admin.Infrastructure;
using Taxi.Persistence;
using Taxi.Persistence.Events;
using Taxi.Shared;
using Taxi.Shared.Panel;
using Taxi.Shared.Settings;

namespace Taxi.Modules.Admin;

/// <summary>The pages of the admin panel, indicators, reports and exports.</summary>
public sealed class AdminModule : IModule
{
    /// <inheritdoc />
    public string Name => ModuleNames.Admin;

    /// <inheritdoc />
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<AdminDbContext>(Name);
        services.AddSettings(AppSettings.All);
        services.AddSettingOrders(AppSettings.Orders);
        services.AddSettings(FeatureFlags.All);
        services.AddSettings(PanelSettings.All);
        services.AddSingleton<SettingCatalog>();
        services.AddSingleton<SettingCache>();
        services.AddSingleton<ISettings>(provider => provider.GetRequiredService<SettingCache>());
        services.AddSingleton<ISettingCache>(provider => provider.GetRequiredService<SettingCache>());
        services.AddHostedService<SettingRefresher>();
        services.AddScoped<ISettingStore, SettingStore>();
        services.AddScoped<SettingService>();
        services.AddScoped<FirstView>();
        services.AddScoped<AppConfigQuery>();
        ClientMapSettings.AddTo(services);
        services.AddEventHandler<SettingChanged, SettingChangedHandler>();
        services.AddScoped<IPanelAccess, PanelAccess>();
        services.AddScoped<IAccessRecords, AccessRecords>();
        services.AddPanel();
    }

    /// <inheritdoc />
    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapAppConfig();
        endpoints.MapPanel();
    }
}
