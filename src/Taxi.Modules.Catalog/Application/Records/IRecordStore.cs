using Taxi.Modules.Catalog.Domain;

namespace Taxi.Modules.Catalog.Application.Records;

/// <summary>Where the records of one kind are kept.</summary>
internal interface IRecordStore<TRecord>
    where TRecord : CatalogRecord
{
    /// <summary>
    /// Runs one change while no other change of the catalog runs, so that a rule about several records
    /// holds. What the step did is saved together with the entries of the audit log. When the step throws,
    /// nothing is saved, and the next step begins with what is stored.
    /// </summary>
    Task<T> ChangeAsync<T>(Func<Task<T>> step, CancellationToken cancellationToken);

    /// <summary>The record, to change it inside a step, or null.</summary>
    Task<TRecord?> FindAsync(Guid id, CancellationToken cancellationToken);

    void Add(TRecord record);

    void Remove(TRecord record);
}
