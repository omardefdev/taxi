using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Shared;

namespace Taxi.Modules.Trips;

/// <summary>The trip request, the state machine, trip events, the trip code, cancellation, history and ratings.</summary>
public sealed class TripsModule : IModule
{
    /// <inheritdoc />
    public string Name => ModuleNames.Trips;

    /// <inheritdoc />
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
    }

    /// <inheritdoc />
    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
    }
}
