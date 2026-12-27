using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;

namespace Taxi.Modules.Trips.Application;

/// <summary>Keeps a service type and a vehicle in the catalog as long as a trip names them, and a trip is never deleted (F-15/AC-3).</summary>
internal sealed class TripUse(ITripStore store) : ICatalogUse
{
    public LocalizedText Reason { get; } = new("تستخدمه رحلة.", "A trip uses it.");

    public Task<bool> IsUsedAsync(CatalogRecordKind kind, Guid id, CancellationToken cancellationToken) => kind switch
    {
        CatalogRecordKind.ServiceType => store.NamesServiceTypeAsync(id, cancellationToken),
        CatalogRecordKind.Vehicle => store.NamesVehicleAsync(id, cancellationToken),
        // A trip keeps the fare rule and no zone. The fare rule keeps its zone itself.
        _ => Task.FromResult(false),
    };
}
