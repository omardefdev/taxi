using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Taxi.Persistence.Events;

/// <summary>
/// Delivers one stored event to its handlers. The event is claimed with a lock on its row, which
/// the open transaction holds until the result is written. When the process or its connection
/// ends before that, the database releases the lock and the event is free again.
/// </summary>
internal sealed partial class EventDelivery(
    IServiceScopeFactory scopes,
    IEnumerable<EventSubscription> subscriptions,
    EventSignal signal,
    IOptions<EventOptions> options,
    TimeProvider clock,
    ILogger<EventDelivery> logger)
{
    private readonly ILookup<string, EventSubscription> _subscriptions =
        subscriptions.ToLookup(subscription => subscription.EventName, StringComparer.Ordinal);

    /// <summary>Handles the next event of a module. Returns false when none is waiting.</summary>
    public async Task<bool> HandleNextAsync(Type contextType, CancellationToken stopping)
    {
        await using var scope = scopes.CreateAsyncScope();
        var context = (ModuleDbContext)scope.ServiceProvider.GetRequiredService(contextType);
        await using var claim = await context.Database.BeginTransactionAsync(stopping);
        if (await ClaimAsync(context, stopping) is not { } stored)
        {
            return false;
        }

        // More may be waiting, so the next worker looks while this one is busy.
        signal.Notify(context.Schema);
        await DeliverAsync(stored, stopping);

        // The handlers are done, so the result is written even when the server stops now.
        await context.SaveChangesAsync(CancellationToken.None);
        await claim.CommitAsync(CancellationToken.None);
        return true;
    }

    /// <summary>
    /// The oldest event that is due and is the first of its key. An event that another instance
    /// holds is skipped, and because it still waits, it also holds back the later ones of its key.
    /// </summary>
    private async Task<OutboxEvent?> ClaimAsync(ModuleDbContext context, CancellationToken cancellationToken)
    {
        var table = $"{context.Schema}.{EventTables.Outbox}";
        var sql =
            $$"""
            SELECT e.* FROM {{table}} AS e
            WHERE e.handled_at IS NULL AND e.parked_at IS NULL AND e.next_attempt_at <= {0}
              AND NOT EXISTS (
                SELECT 1 FROM {{table}} AS earlier
                WHERE earlier.handled_at IS NULL AND earlier.parked_at IS NULL
                  AND earlier.ordering_key = e.ordering_key
                  AND (earlier.sequence, earlier.ordinal, earlier.id) < (e.sequence, e.ordinal, e.id))
            ORDER BY e.next_attempt_at
            LIMIT 1
            FOR UPDATE OF e SKIP LOCKED
            """;
        return (await context.Set<OutboxEvent>().FromSqlRaw(sql, clock.GetUtcNow()).ToListAsync(cancellationToken))
            .SingleOrDefault();
    }

    private async Task DeliverAsync(OutboxEvent stored, CancellationToken stopping)
    {
        using var trace = StartTrace(stored);
        string? error = null;
        var isLater = false;
        foreach (var subscription in _subscriptions[stored.Type])
        {
            // A worker can still get an event that another one gave back because the server stops.
            stopping.ThrowIfCancellationRequested();
            if (stored.CompletedHandlers.Contains(subscription.Handler, StringComparer.Ordinal))
            {
                continue;
            }

            try
            {
                await CallAsync(subscription, stored, stopping);
                stored.CompletedHandlers.Add(subscription.Handler);
            }
            catch (NotNowException)
            {
                isLater = true;
            }
#pragma warning disable CA1031 // Whatever a handler throws, the event is tried again.
            // When the server stops, the event is given back without counting a failure.
            catch (Exception failure) when (!stopping.IsCancellationRequested)
#pragma warning restore CA1031
            {
                error = $"{subscription.Handler}: {failure.GetType().Name}";
                LogFailed(logger, stored.Type, stored.Id, subscription.Handler, stored.Attempts + 1, failure);
            }
        }

        if (error is null && isLater)
        {
            // No failure, so it never parks, and whoever is away has said so in the log already.
            stored.Postpone(clock.GetUtcNow() + options.Value.PauseOfLater);
        }
        else if (error is null)
        {
            stored.MarkHandled(clock.GetUtcNow());
        }
        else if (stored.MarkFailed(error, clock.GetUtcNow(), options.Value))
        {
            LogParked(logger, stored.Type, stored.Id, stored.Attempts, error);
        }
    }

    private async Task CallAsync(EventSubscription subscription, OutboxEvent stored, CancellationToken stopping)
    {
        using var patience = new CancellationTokenSource(options.Value.HandlerTimeout, clock);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(patience.Token, stopping);
        await using var scope = scopes.CreateAsyncScope();
        await subscription.HandleAsync(scope.ServiceProvider, stored, either.Token);
    }

    private static Activity StartTrace(OutboxEvent stored)
    {
        var trace = new Activity("event");
        if (stored.TraceParent is not null)
        {
            trace.SetParentId(stored.TraceParent);
        }

        return trace.Start();
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Event {EventType} {EventId}: {Handler} failed, attempt {Attempt}")]
    private static partial void LogFailed(
        ILogger logger, string eventType, Guid eventId, string handler, int attempt, Exception failure);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Event {EventType} {EventId} is parked after {Attempts} attempts: {Error}")]
    private static partial void LogParked(ILogger logger, string eventType, Guid eventId, int attempts, string error);
}
