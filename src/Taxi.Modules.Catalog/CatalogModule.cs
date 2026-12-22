using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Shared;

namespace Taxi.Modules.Catalog;

/// <summary>Service types, vehicles, zones, fare rules, the fare estimate and the final fare.</summary>
public sealed class CatalogModule : IModule
{
    /// <inheritdoc />
    public string Name => ModuleNames.Catalog;

    /// <inheritdoc />
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
    }

    /// <inheritdoc />
    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
    }
}
