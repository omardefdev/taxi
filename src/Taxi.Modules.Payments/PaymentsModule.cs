using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Modules.Payments.Infrastructure;
using Taxi.Persistence;
using Taxi.Persistence.Events;
using Taxi.Shared;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Payments;

/// <summary>Cash and its handover, and later the ledger, the wallets and the gateways.</summary>
public sealed class PaymentsModule : IModule
{
    /// <inheritdoc />
    public string Name => ModuleNames.Payments;

    /// <inheritdoc />
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<PaymentsDbContext>(Name);
        services.AddInboxEventHandler<PaymentsDbContext, TripCompleted, CompletedTrips>();
    }

    /// <inheritdoc />
    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
    }
}
