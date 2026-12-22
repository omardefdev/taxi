using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Shared;

namespace Taxi.Modules.Payments;

/// <summary>Cash and its handover, and later the ledger, the wallets and the gateways.</summary>
public sealed class PaymentsModule : IModule
{
    /// <inheritdoc />
    public string Name => ModuleNames.Payments;

    /// <inheritdoc />
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
    }

    /// <inheritdoc />
    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
    }
}
