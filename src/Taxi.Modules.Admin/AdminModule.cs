using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Shared;

namespace Taxi.Modules.Admin;

/// <summary>The pages of the admin panel, indicators, reports and exports.</summary>
public sealed class AdminModule : IModule
{
    /// <inheritdoc />
    public string Name => ModuleNames.Admin;

    /// <inheritdoc />
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
    }

    /// <inheritdoc />
    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
    }
}
