using Taxi.Modules.Admin;
using Taxi.Modules.Catalog;
using Taxi.Modules.Dispatch;
using Taxi.Modules.Identity;
using Taxi.Modules.Messaging;
using Taxi.Modules.Payments;
using Taxi.Modules.Support;
using Taxi.Modules.Tracking;
using Taxi.Modules.Trips;
using Taxi.Shared;

namespace Taxi.Host;

/// <summary>
/// The one list of the modules. The host never finds a module by scanning: a module that is not
/// in this list does not exist for the server.
/// </summary>
public static class HostModules
{
    /// <summary>The nine modules, in the order of BUILD-PLAN.</summary>
    public static IReadOnlyList<IModule> All { get; } =
    [
        new IdentityModule(),
        new CatalogModule(),
        new TripsModule(),
        new DispatchModule(),
        new TrackingModule(),
        new PaymentsModule(),
        new MessagingModule(),
        new SupportModule(),
        new AdminModule(),
    ];

    /// <summary>Registers every module and lets it add its services.</summary>
    public static void AddModules(this IServiceCollection services, IConfiguration configuration)
    {
        foreach (var module in All)
        {
            services.AddSingleton(module);
            module.AddServices(services, configuration);
        }
    }

    /// <summary>Lets every module map its endpoints.</summary>
    public static void MapModules(this IEndpointRouteBuilder endpoints)
    {
        foreach (var module in endpoints.ServiceProvider.GetServices<IModule>())
        {
            module.MapEndpoints(endpoints);
        }
    }
}
