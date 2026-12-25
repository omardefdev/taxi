using Taxi.Modules.Catalog.Domain;
using Taxi.Shared.Audit;
using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Catalog.Application.Records;

/// <summary>
/// What every change of a record of the catalog has in common (PLAN-14 sections 3.6 and 3.7): one change at
/// a time, the version that somebody read, one entry in the audit log with every changed field, and no
/// deletion of a record that something uses.
/// </summary>
internal sealed class RecordChanges(IEnumerable<ICatalogUse> uses, IAuditLog audit, TimeProvider clock)
{
    /// <summary>The time and the identifier of a new record.</summary>
    public (Guid Id, DateTimeOffset Now) New()
    {
        var now = clock.GetUtcNow();
        return (Guid.CreateVersion7(now), now);
    }

    /// <summary>Adds a record.</summary>
    /// <param name="store">Where it is kept.</param>
    /// <param name="kind">The kind in the audit log, for example <c>service_type</c>.</param>
    /// <param name="actor">Who does it.</param>
    /// <param name="record">The new record.</param>
    /// <param name="check">Refuses a record that breaks a rule with others.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    public Task<Guid> AddAsync<TRecord>(
        IRecordStore<TRecord> store, string kind, Actor actor, TRecord record, Func<TRecord, Task> check, CancellationToken cancellationToken)
        where TRecord : CatalogRecord => store.ChangeAsync(
        async () =>
        {
            await check(record);
            store.Add(record);
            Record(actor, kind, "added", record.Id, [.. record.Values.Select(field => AuditChange.Of(field.Field, null, field.Value))]);
            return record.Id;
        },
        cancellationToken);

    /// <summary>Changes a record that nobody changed since it was read. What stays the same writes no entry.</summary>
    public Task ChangeAsync<TRecord>(
        IRecordStore<TRecord> store,
        string kind,
        Actor actor,
        Guid id,
        long rowVersion,
        Func<TRecord, Task> change,
        Func<TRecord, Task> check,
        CancellationToken cancellationToken)
        where TRecord : CatalogRecord => store.ChangeAsync(
        async () =>
        {
            var record = await FindAsync(store, id, rowVersion, cancellationToken);
            var before = record.Values;
            await change(record);
            var changes = before.Zip(record.Values)
                .Where(pair => pair.First.Value != pair.Second.Value)
                .Select(pair => AuditChange.Of(pair.First.Field, pair.First.Value, pair.Second.Value))
                .ToList();
            if (changes.Count > 0)
            {
                await check(record);
                record.UpdatedAt = clock.GetUtcNow();
                Record(actor, kind, "changed", id, changes);
            }

            return true;
        },
        cancellationToken);

    /// <summary>Deletes a record that nothing uses.</summary>
    /// <param name="store">Where it is kept.</param>
    /// <param name="kind">The kind in the audit log.</param>
    /// <param name="actor">Who does it.</param>
    /// <param name="id">The record.</param>
    /// <param name="rowVersion">The version that the actor read.</param>
    /// <param name="usedAs">What the other modules know it as, or null when only this module can use it.</param>
    /// <param name="countVehicles">Counts the vehicles that have it, or null when no vehicle can.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    public Task RemoveAsync<TRecord>(
        IRecordStore<TRecord> store,
        string kind,
        Actor actor,
        Guid id,
        long rowVersion,
        CatalogRecordKind? usedAs,
        Func<Task<int>>? countVehicles,
        CancellationToken cancellationToken)
        where TRecord : CatalogRecord => store.ChangeAsync(
        async () =>
        {
            var record = await FindAsync(store, id, rowVersion, cancellationToken);
            if (countVehicles is not null && await countVehicles() is > 0 and var vehicles)
            {
                throw new AppException(CatalogErrors.RecordInUse) { InTheWay = vehicles };
            }

            if (usedAs is { } known && await IsUsedByOthersAsync(known, id, cancellationToken))
            {
                throw new AppException(CatalogErrors.RecordInUse);
            }

            store.Remove(record);
            Record(actor, kind, "removed", id, [.. record.Values.Select(field => AuditChange.Of(field.Field, field.Value, null))]);
            return true;
        },
        cancellationToken);

    private async Task<bool> IsUsedByOthersAsync(CatalogRecordKind kind, Guid id, CancellationToken cancellationToken)
    {
        foreach (var use in uses)
        {
            if (await use.IsUsedAsync(kind, id, cancellationToken))
            {
                return true;
            }
        }

        return false;
    }

    private static async Task<TRecord> FindAsync<TRecord>(
        IRecordStore<TRecord> store, Guid id, long rowVersion, CancellationToken cancellationToken)
        where TRecord : CatalogRecord
    {
        var record = await store.FindAsync(id, cancellationToken) ?? throw new AppException(CommonErrors.NotFound);
        return record.RowVersion == rowVersion ? record : throw new AppException(CommonErrors.VersionConflict);
    }

    /// <summary>A field without a value before and after says nothing, so it is left out.</summary>
    private void Record(Actor actor, string kind, string verb, Guid id, IReadOnlyList<AuditChange> changes) => audit.Record(
        actor, new($"catalog.{kind}.{verb}", kind, id.ToString(), [.. changes.Where(change => change.Before.Count + change.After.Count > 0)]));
}
