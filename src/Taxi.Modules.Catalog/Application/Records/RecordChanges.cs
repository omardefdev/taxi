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
    /// <param name="store">Where it is kept.</param>
    /// <param name="kind">The kind in the audit log.</param>
    /// <param name="actor">Who does it.</param>
    /// <param name="id">The record.</param>
    /// <param name="rowVersion">The version that the actor read.</param>
    /// <param name="change">Writes the new values into the record.</param>
    /// <param name="check">Refuses new values that break a rule with others.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    /// <param name="refuse">Refuses a record that cannot be changed at all, or null for a kind without such a state.</param>
    public Task ChangeAsync<TRecord>(
        IRecordStore<TRecord> store,
        string kind,
        Actor actor,
        Guid id,
        long rowVersion,
        Func<TRecord, Task> change,
        Func<TRecord, Task> check,
        CancellationToken cancellationToken,
        Action<TRecord, DateTimeOffset>? refuse = null)
        where TRecord : CatalogRecord => store.ChangeAsync(
        async () =>
        {
            var record = await FindAsync(store, id, rowVersion, refuse, clock.GetUtcNow(), cancellationToken);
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

    /// <summary>
    /// Takes a record from one state into another one. The entry has a verb of its own and the fields that the
    /// step names.
    /// </summary>
    /// <param name="store">Where it is kept.</param>
    /// <param name="kind">The kind in the audit log.</param>
    /// <param name="verb">What happened, for example <c>published</c>.</param>
    /// <param name="actor">Who does it.</param>
    /// <param name="id">The record.</param>
    /// <param name="rowVersion">The version that the actor read.</param>
    /// <param name="refuse">Refuses a record whose state allows no such step.</param>
    /// <param name="step">Checks and changes the record, and returns the fields of the entry.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    public Task StepAsync<TRecord>(
        IRecordStore<TRecord> store,
        string kind,
        string verb,
        Actor actor,
        Guid id,
        long rowVersion,
        Action<TRecord, DateTimeOffset> refuse,
        Func<TRecord, DateTimeOffset, Task<IReadOnlyList<AuditChange>>> step,
        CancellationToken cancellationToken)
        where TRecord : CatalogRecord => store.ChangeAsync(
        async () =>
        {
            // Read behind the lock, so that a step that waited for it does not work with an old time.
            var now = clock.GetUtcNow();
            var record = await FindAsync(store, id, rowVersion, refuse, now, cancellationToken);
            Record(actor, kind, verb, id, await step(record, now));
            record.UpdatedAt = now;
            return true;
        },
        cancellationToken);

    /// <summary>Deletes a record that nothing uses.</summary>
    /// <param name="store">Where it is kept.</param>
    /// <param name="kind">The kind in the audit log.</param>
    /// <param name="actor">Who does it.</param>
    /// <param name="id">The record.</param>
    /// <param name="rowVersion">The version that the actor read.</param>
    /// <param name="usedAs">What its users know it as, or null when only a vehicle can use it, or nothing.</param>
    /// <param name="countVehicles">Counts the vehicles that have it, or null when no vehicle can.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    /// <param name="refuse">Refuses a record that cannot be deleted at all, or null for a kind without such a state.</param>
    public Task RemoveAsync<TRecord>(
        IRecordStore<TRecord> store,
        string kind,
        Actor actor,
        Guid id,
        long rowVersion,
        CatalogRecordKind? usedAs,
        Func<Task<int>>? countVehicles,
        CancellationToken cancellationToken,
        Action<TRecord, DateTimeOffset>? refuse = null)
        where TRecord : CatalogRecord => store.ChangeAsync(
        async () =>
        {
            var record = await FindAsync(store, id, rowVersion, refuse, clock.GetUtcNow(), cancellationToken);
            if (countVehicles is not null && await countVehicles() is > 0 and var vehicles)
            {
                throw new AppException(CatalogErrors.RecordInUse) { InTheWay = vehicles };
            }

            if (usedAs is { } known && await FindUseAsync(known, id, cancellationToken) is { } use)
            {
                throw new AppException(CatalogErrors.RecordInUse) { Reason = use.Reason };
            }

            store.Remove(record);
            Record(actor, kind, "removed", id, [.. record.Values.Select(field => AuditChange.Of(field.Field, field.Value, null))]);
            return true;
        },
        cancellationToken);

    private async Task<ICatalogUse?> FindUseAsync(CatalogRecordKind kind, Guid id, CancellationToken cancellationToken)
    {
        foreach (var use in uses)
        {
            if (await use.IsUsedAsync(kind, id, cancellationToken))
            {
                return use;
            }
        }

        return null;
    }

    private static async Task<TRecord> FindAsync<TRecord>(
        IRecordStore<TRecord> store, Guid id, long rowVersion, Action<TRecord, DateTimeOffset>? refuse, DateTimeOffset now, CancellationToken cancellationToken)
        where TRecord : CatalogRecord
    {
        var record = await store.FindAsync(id, cancellationToken) ?? throw new AppException(CommonErrors.NotFound);
        refuse?.Invoke(record, now);
        return record.RowVersion == rowVersion ? record : throw new AppException(CommonErrors.VersionConflict);
    }

    /// <summary>A field without a value before and after says nothing, so it is left out.</summary>
    private void Record(Actor actor, string kind, string verb, Guid id, IReadOnlyList<AuditChange> changes) => audit.Record(
        actor, new($"catalog.{kind}.{verb}", kind, id.ToString(), [.. changes.Where(change => change.Before.Count + change.After.Count > 0)]));
}
