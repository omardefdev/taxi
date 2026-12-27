using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Modules.Trips.Application;
using Taxi.Shared;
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
        services.AddSettings(TripSettings.All);
        services.AddRealtimeEvent<TripStatusChanged>();
    }

    /// <inheritdoc />
    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
    }
}
