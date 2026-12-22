using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Taxi.Shared;

/// <summary>
/// The contract between the host and a module. Each module has exactly one public type that
/// implements it, <c>&lt;Name&gt;Module</c>, and the host calls it. Nothing else of a module is
/// known to the host.
/// </summary>
public interface IModule
{
    /// <summary>The name of the module, one of <see cref="ModuleNames"/>.</summary>
    string Name { get; }

    /// <summary>Adds the services of the module.</summary>
    void AddServices(IServiceCollection services, IConfiguration configuration);

    /// <summary>Maps the endpoints of the module.</summary>
    void MapEndpoints(IEndpointRouteBuilder endpoints);
}
