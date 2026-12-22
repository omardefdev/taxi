using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Shared;

namespace Taxi.Modules.Identity;

/// <summary>Accounts of riders, drivers and staff, verification codes, sessions, roles, consent and the deletion of an account.</summary>
public sealed class IdentityModule : IModule
{
    /// <inheritdoc />
    public string Name => ModuleNames.Identity;

    /// <inheritdoc />
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
    }

    /// <inheritdoc />
    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
    }
}
