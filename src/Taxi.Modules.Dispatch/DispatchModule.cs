using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Shared;

namespace Taxi.Modules.Dispatch;

/// <summary>Available drivers, offers and their deadlines, and the three modes of dispatch.</summary>
public sealed class DispatchModule : IModule
{
    /// <inheritdoc />
    public string Name => ModuleNames.Dispatch;

    /// <inheritdoc />
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
    }

    /// <inheritdoc />
    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
    }
}
