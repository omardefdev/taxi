namespace Taxi.Shared.Catalog;

/// <summary>
/// Says whether a module uses a record of the catalog. A module that keeps the identifier of one
/// implements it, and may register several. Before a deletion the module Catalog asks all of them. While
/// nobody implements it, no other module uses a record.
/// </summary>
public interface ICatalogUse
{
    Task<bool> IsUsedAsync(CatalogRecordKind kind, Guid id, CancellationToken cancellationToken);
}

/// <summary>The records of the catalog that another module can use. Only a vehicle uses a vehicle type.</summary>
public enum CatalogRecordKind
{
    ServiceType,
    Vehicle,
    Zone,
}
