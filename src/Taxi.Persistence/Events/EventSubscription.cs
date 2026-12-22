using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Taxi.Shared.Events;

namespace Taxi.Persistence.Events;

/// <summary>A handler of one event, as the dispatcher calls it. Every call has a scope of its own.</summary>
internal sealed record EventSubscription(
    string EventName,
    string Handler,
    Func<IServiceProvider, OutboxEvent, CancellationToken, Task> HandleAsync);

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
        services.Add<TEvent, THandler>(async (scope, stored, cancellationToken) =>
        {
            var context = scope.GetRequiredService<TContext>();
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            if (await IsNewAsync(context, stored.Id, NameOf<THandler>(), scope.GetRequiredService<TimeProvider>(), cancellationToken))
            {
                await scope.GetRequiredService<THandler>().HandleAsync(stored.ToEnvelope<TEvent>(), cancellationToken);
                await context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
        });

    private static IServiceCollection Add<TEvent, THandler>(
        this IServiceCollection services, Func<IServiceProvider, OutboxEvent, CancellationToken, Task> handle)
        where TEvent : IDomainEvent
        where THandler : class, IHandles<TEvent>
    {
        _ = EventName.Parse(TEvent.EventName);
        services.TryAddScoped<THandler>();
        return services.AddSingleton(new EventSubscription(TEvent.EventName, NameOf<THandler>(), handle));
    }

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
