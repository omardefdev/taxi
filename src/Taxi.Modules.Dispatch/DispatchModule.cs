using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Modules.Dispatch.Api;
using Taxi.Modules.Dispatch.Application;
using Taxi.Modules.Dispatch.Infrastructure;
using Taxi.Persistence;
using Taxi.Persistence.Events;
using Taxi.Shared;
using Taxi.Shared.Dispatch;
using Taxi.Shared.Identity;
using Taxi.Shared.Realtime;
using Taxi.Shared.Settings;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Dispatch;

/// <summary>Available drivers, offers and their deadlines, and the three modes of dispatch.</summary>
public sealed class DispatchModule : IModule
{
    /// <inheritdoc />
    public string Name => ModuleNames.Dispatch;

    /// <inheritdoc />
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<DispatchDbContext>(Name);
        services.AddSettings(DispatchSettings.All);
        services.AddSettingOrders(DispatchSettings.Orders);
        services.AddRealtimeEvent<DriverStateChanged>();
        services.AddRealtimeEvent<OfferCreated>();
        services.AddRealtimeEvent<OfferWithdrawn>();

        services.AddScoped<IDriverStates, DriverStateStore>();
        services.AddScoped<ISearchStore, SearchStore>();
        services.AddScoped<DriverWork>();
        services.AddScoped<Candidates>();
        services.AddInboxEventHandler<DispatchDbContext, TripCompleted, TripsThatEnded>();
        services.AddInboxEventHandler<DispatchDbContext, TripCancelled, TripsThatEnded>();
        services.AddInboxEventHandler<DispatchDbContext, TripReturnedToSearch, TripsThatEnded>();
        services.AddInboxEventHandler<DispatchDbContext, SessionEnded, SessionsThatEnded>();

        services.AddScoped<PresenceRound>();
        services.AddOptions<PresenceWatchOptions>();
        services.AddHostedService<PresenceWatch>();
    }

    /// <inheritdoc />
    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapDriverState();
}
