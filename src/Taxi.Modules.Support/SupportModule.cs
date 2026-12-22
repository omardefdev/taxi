using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Modules.Support.Application;
using Taxi.Modules.Support.Infrastructure;
using Taxi.Persistence;
using Taxi.Persistence.Events;
using Taxi.Shared;
using Taxi.Shared.Audit;

namespace Taxi.Modules.Support;

/// <summary>Complaints, the audit log, reports for the authority and the retention of data.</summary>
public sealed class SupportModule : IModule
{
    /// <inheritdoc />
    public string Name => ModuleNames.Support;

    /// <inheritdoc />
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<SupportDbContext>(Name);
        services.AddAuditReceiver<SupportDbContext, AuditEntries>();
        services.AddScoped<IAuditEntries, AuditEntries>();
        services.AddScoped<IAuditReader, AuditReader>();
    }

    /// <inheritdoc />
    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
    }
}
