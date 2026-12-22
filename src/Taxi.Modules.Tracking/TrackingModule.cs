using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Shared;

namespace Taxi.Modules.Tracking;

/// <summary>Received locations, the last location of each driver, the archive of tracks and the live map.</summary>
public sealed class TrackingModule : IModule
{
    /// <inheritdoc />
    public string Name => ModuleNames.Tracking;

    /// <inheritdoc />
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
    }

    /// <inheritdoc />
    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
    }
}
