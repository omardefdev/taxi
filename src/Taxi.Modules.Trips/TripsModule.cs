using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Modules.Trips.Api;
using Taxi.Modules.Trips.Application;
using Taxi.Modules.Trips.Infrastructure;
using Taxi.Persistence;
using Taxi.Shared;
using Taxi.Shared.Catalog;
using Taxi.Shared.Realtime;
using Taxi.Shared.Settings;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips;

/// <summary>The trip request, the state machine, trip events, the trip code, cancellation, history and ratings.</summary>
public sealed class TripsModule : IModule
{
    /// <inheritdoc />
    public string Name => ModuleNames.Trips;

    /// <inheritdoc />
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<TripsDbContext>(Name);
        services.AddSettings(TripSettings.All);
        services.AddRealtimeEvent<TripStatusChanged>();
        services.AddRealtimeEvent<TripCodeRenewed>();

        services.AddScoped<ITripStore, TripStore>();
        services.AddScoped<TripNews>();
        services.AddScoped<TripSteps>();
        services.AddScoped<TripRequests>();
        services.AddScoped<TripReading>();
        services.AddScoped<TripHistory>();
        services.AddScoped<IRatingStore, RatingStore>();
        services.AddScoped<TripRatings>();
        services.AddScoped<TripRide>();
        services.AddScoped<TripCancellation>();
        services.AddScoped<IStaffTrips, StaffTrips>();
        services.AddScoped<ITripCodes, TripCodes>();
        services.AddScoped<ITripCodeStore, TripCodeStore>();
        services.AddSingleton<ICodeDigits, RandomDigits>();
        services.AddSingleton<ICodeSeal, CodeSeal>();
        services.AddSingleton<OpenedCodes>();
        services.AddScoped<ITripDispatch, TripDispatch>();
        services.AddScoped<IOpenTrips, OpenTrips>();
        services.AddScoped<ITripNumbers, TripNumbers>();
        services.AddScoped<ITripFollowers, TripFollowers>();
        services.AddScoped<ICatalogUse, TripUse>();

        services.AddScoped<LatePayments>();
        services.AddOptions<LatePaymentOptions>();
        services.AddHostedService<LatePaymentWatch>();
        services.AddSingleton<CodeMessageSignal>();
        services.AddScoped<ICodeMessageStore, CodeMessageStore>();
        services.AddSingleton<CodeMessages>();
        services.AddOptions<CodeMessageOptions>();
        services.AddHostedService<CodeMessageWatch>();
        services.AddScoped<LostSignals>();
        services.AddOptions<LostSignalOptions>();
        services.AddHostedService<LostSignalWatch>();
    }

    /// <inheritdoc />
    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapTrips();
}
