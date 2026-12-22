using System.Collections.Concurrent;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Taxi.Persistence.Events;

/// <summary>Wakes a waiting worker of a module when this instance knows of an event.</summary>
internal sealed class EventSignal
{
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _signals = new(StringComparer.Ordinal);

    public void Notify(string schema)
    {
        var signal = Of(schema);
        lock (signal)
        {
            // One is enough: each worker that finds an event wakes the next one.
            if (signal.CurrentCount == 0)
            {
                signal.Release();
            }
        }
    }

    /// <summary>Returns after a signal, or when the time is over.</summary>
    public Task WaitAsync(string schema, TimeSpan longest, CancellationToken cancellationToken) =>
        Of(schema).WaitAsync(longest, cancellationToken);

    private SemaphoreSlim Of(string schema) => _signals.GetOrAdd(schema, _ => new SemaphoreSlim(0));
}

/// <summary>
/// Gives the signal after a save and after a commit. Within an open transaction the one after the
/// save comes too early and finds nothing, and the one after the commit finds the event.
/// </summary>
internal sealed class EventSignalInterceptor(EventSignal signal) : SaveChangesInterceptor, IDbTransactionInterceptor
{
    public override ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        Notify(eventData.Context);
        return ValueTask.FromResult(result);
    }

    public Task TransactionCommittedAsync(
        DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        Notify(eventData.Context);
        return Task.CompletedTask;
    }

    private void Notify(DbContext? context)
    {
        if (context is ModuleDbContext module && module.HasEvents() && module.Set<OutboxEvent>().Local.Any(stored => stored.IsNew))
        {
            signal.Notify(module.Schema);
        }
    }
}
