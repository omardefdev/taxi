using Taxi.Shared.Errors;

namespace Taxi.Shared.Catalog;

/// <summary>
/// Says whether something uses a record of the catalog. A module that keeps the identifier of one
/// implements it, and may register several. Before a deletion the module Catalog asks all of them. It
/// answers for its own fare rules in the same way.
/// </summary>
public interface ICatalogUse
{
    /// <summary>
    /// A sentence that says what uses the record, for the person who would delete it. Null says no more than
    /// that something does.
    /// </summary>
    LocalizedText? Reason => null;

    Task<bool> IsUsedAsync(CatalogRecordKind kind, Guid id, CancellationToken cancellationToken);
}

/// <summary>The records of the catalog that another module can use. Only a vehicle uses a vehicle type.</summary>
public enum CatalogRecordKind
{
    ServiceType,
    Vehicle,
    Zone,
}
