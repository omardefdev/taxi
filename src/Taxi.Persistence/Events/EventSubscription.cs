using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Taxi.Shared;
using Taxi.Shared.Audit;
using Taxi.Shared.Events;
using Taxi.Shared.Realtime;

namespace Taxi.Persistence.Events;

/// <summary>A handler of one event, as the dispatcher calls it. Every call has a scope of its own.</summary>
internal sealed record EventSubscription(
    string EventName,
    string Handler,
    Func<IServiceProvider, OutboxEvent, CancellationToken, Task> HandleAsync);

/// <summary>A handler cannot do its work at this moment, through no fault of its own or of the event.</summary>
internal sealed class NotNowException : Exception;

/// <summary>How a module registers its handlers.</summary>
public static class EventSubscriptions
{
    /// <summary>
    /// A handler that writes nothing to the database, and for which a second call is harmless: it
    /// refreshes something in memory, or it sends to clients that ignore a known event.
    /// </summary>
    public static IServiceCollection AddEventHandler<TEvent, THandler>(this IServiceCollection services)
        where TEvent : IDomainEvent
        where THandler : class, IHandles<TEvent> =>
        services.Add<TEvent, THandler>((scope, stored, cancellationToken) =>
            scope.GetRequiredService<THandler>().HandleAsync(stored.ToEnvelope<TEvent>(), cancellationToken));

    /// <summary>
    /// A handler that writes to the database of its module. Its writes, the events that it
    /// publishes and the note in the inbox are one transaction, so an event that comes twice
    /// changes nothing the second time. The handler does not have to save.
    /// </summary>
    public static IServiceCollection AddInboxEventHandler<TContext, TEvent, THandler>(this IServiceCollection services)
        where TContext : ModuleDbContext
        where TEvent : IDomainEvent
        where THandler : class, IHandles<TEvent> =>
        services.Add<TEvent, THandler>(Once<TContext, THandler>((handler, stored, cancellationToken) =>
            handler.HandleAsync(stored.ToEnvelope<TEvent>(), cancellationToken)));

    /// <summary>
    /// The one receiver of the audit records, which every module stores under a name of its own. Each
    /// record is written once, together with its note in the inbox.
    /// </summary>
    public static IServiceCollection AddAuditReceiver<TContext, TReceiver>(this IServiceCollection services)
        where TContext : ModuleDbContext
        where TReceiver : class, IAuditReceiver
    {
        foreach (var module in ModuleNames.All)
        {
            services.Add<TReceiver>(AuditLog.EventOf(ModuleSchema.Of(module)), Once<TContext, TReceiver>((receiver, stored, cancellationToken) =>
                receiver.ReceiveAsync(stored.Id, stored.OccurredAt, stored.Read<AuditRecorded>(), cancellationToken)));
        }

        return services;
    }

    /// <summary>
    /// The one receiver of the messages for the realtime channel, which every module stores under a name
    /// of its own. It writes nothing, and a client ignores a message that it has seen, so it needs no inbox.
    /// </summary>
    public static IServiceCollection AddRealtimeReceiver<TReceiver>(this IServiceCollection services)
        where TReceiver : class, IRealtimeDelivery
    {
        foreach (var module in ModuleNames.All)
        {
            services.Add<TReceiver>(RealtimeOutbox.EventOf(module), async (scope, stored, cancellationToken) =>
            {
                if (!await scope.GetRequiredService<TReceiver>().DeliverAsync(
                    stored.Id, stored.OccurredAt, stored.Read<RealtimeMessage>(), cancellationToken))
                {
                    throw new NotNowException();
                }
            });
        }

        return services;
    }

    private static IServiceCollection Add<TEvent, THandler>(
        this IServiceCollection services, Func<IServiceProvider, OutboxEvent, CancellationToken, Task> handle)
        where TEvent : IDomainEvent
        where THandler : class, IHandles<TEvent> => services.Add<THandler>(TEvent.EventName, handle);

    private static IServiceCollection Add<THandler>(
        this IServiceCollection services, string eventName, Func<IServiceProvider, OutboxEvent, CancellationToken, Task> handle)
        where THandler : class
    {
        _ = EventName.Parse(eventName);
        services.TryAddScoped<THandler>();
        return services.AddSingleton(new EventSubscription(eventName, NameOf<THandler>(), handle));
    }

    /// <summary>The writes of a handler and the note in the inbox, in one transaction.</summary>
    private static Func<IServiceProvider, OutboxEvent, CancellationToken, Task> Once<TContext, THandler>(
        Func<THandler, OutboxEvent, CancellationToken, Task> handle)
        where TContext : ModuleDbContext
        where THandler : class => async (scope, stored, cancellationToken) =>
        {
            var context = scope.GetRequiredService<TContext>();
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            if (await IsNewAsync(context, stored.Id, NameOf<THandler>(), scope.GetRequiredService<TimeProvider>(), cancellationToken))
            {
                await handle(scope.GetRequiredService<THandler>(), stored, cancellationToken);
                await context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
        };

    /// <summary>
    /// Writes the note. While another instance holds the same note in an open transaction, this
    /// statement waits for its end.
    /// </summary>
    private static async Task<bool> IsNewAsync(
        ModuleDbContext context, Guid eventId, string handler, TimeProvider clock, CancellationToken cancellationToken)
    {
        // The name of the schema is a constant of the module. The values are parameters.
        var sql = $"INSERT INTO {context.Schema}.{EventTables.Inbox} (event_id, handler, handled_at) "
            + "VALUES ({0}, {1}, {2}) ON CONFLICT DO NOTHING";
        return await context.Database.ExecuteSqlRawAsync(sql, [eventId, handler, clock.GetUtcNow()], cancellationToken) == 1;
    }

    private static string NameOf<THandler>() => typeof(THandler).FullName!;
}
