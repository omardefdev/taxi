using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Modules.Dispatch.Api;
using Taxi.Modules.Dispatch.Application;
using Taxi.Modules.Dispatch.Infrastructure;
using Taxi.Persistence;
using Taxi.Persistence.Events;
using Taxi.Shared;
using Taxi.Shared.Catalog;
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
        services.AddSingleton<SearchSignal>();
        services.AddSingleton<SearchSignalInterceptor>();
        services.ConfigureDbContext<DispatchDbContext>((provider, options) =>
            options.AddInterceptors(provider.GetRequiredService<SearchSignalInterceptor>()));
        services.AddSettings(DispatchSettings.All);
        services.AddSettingOrders(DispatchSettings.Orders);
        services.AddRealtimeEvent<DriverStateChanged>();
        services.AddRealtimeEvent<OfferCreated>();
        services.AddRealtimeEvent<OfferWithdrawn>();

        services.AddScoped<IDriverStates, DriverStateStore>();
        services.AddScoped<ISearchStore, SearchStore>();
        services.AddScoped<DriverWork>();
        services.AddScoped<Candidates>();
        services.AddScoped<Offers>();
        services.AddScoped<OfferAnswers>();
        services.AddScoped<OfferReceipts>();
        services.AddScoped<IOfferFacts, OfferFacts>();
        services.AddScoped<IStaffDispatch, StaffDispatch>();
        services.AddScoped<ICatalogUse, OfferUse>();
        services.AddSingleton<ITripTurns, TripTurns>();
        services.AddInboxEventHandler<DispatchDbContext, TripCompleted, TripsThatEnded>();
        services.AddInboxEventHandler<DispatchDbContext, TripCancelled, TripsThatEnded>();
        services.AddInboxEventHandler<DispatchDbContext, TripReturnedToSearch, TripsThatEnded>();
        services.AddInboxEventHandler<DispatchDbContext, SessionEnded, SessionsThatEnded>();
        services.AddInboxEventHandler<DispatchDbContext, TripSearchStarted, SearchesThatBegin>();
        services.AddInboxEventHandler<DispatchDbContext, TripReturnedToSearch, SearchesThatBegin>();
        services.AddInboxEventHandler<DispatchDbContext, TripAccepted, SearchesThatEnd>();
        services.AddInboxEventHandler<DispatchDbContext, TripNoDriverFound, SearchesThatEnd>();
        services.AddInboxEventHandler<DispatchDbContext, TripCancelled, SearchesThatEnd>();

        services.AddScoped<PresenceRound>();
        services.AddOptions<PresenceWatchOptions>();
        services.AddHostedService<PresenceWatch>();
        services.AddScoped<SearchSteps>();
        services.AddScoped<SearchRound>();
        services.AddOptions<SearchWatchOptions>();
        services.AddHostedService<SearchWatch>();
    }

    /// <inheritdoc />
    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapDriverState();
        endpoints.MapOffers();
    }
}
