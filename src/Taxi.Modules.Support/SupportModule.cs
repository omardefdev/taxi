using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Shared;

namespace Taxi.Modules.Support;

/// <summary>Complaints, the audit log, reports for the authority and the retention of data.</summary>
public sealed class SupportModule : IModule
{
    /// <inheritdoc />
    public string Name => ModuleNames.Support;

    /// <inheritdoc />
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
    }

    /// <inheritdoc />
    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
    }
}
