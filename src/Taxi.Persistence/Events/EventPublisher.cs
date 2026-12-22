using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Shared.Events;

namespace Taxi.Persistence.Events;

/// <summary>Adds an event to the outbox of the module that its name begins with.</summary>
internal sealed class EventPublisher(IServiceProvider scope, IEnumerable<ModuleContext> contexts, TimeProvider clock) : IEventPublisher
{
    /// <inheritdoc />
    public void Publish<T>(T data, string orderingKey, long sequence)
        where T : IDomainEvent
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(orderingKey);
        var module = EventName.Parse(T.EventName).Module;
        var registered = contexts.SingleOrDefault(context => ModuleSchema.Of(context.Module) == module)
            ?? throw new InvalidOperationException($"{T.EventName}: the module '{module}' has no database context.");

        // The scope has one context per module, so this is the one that holds the change.
        var context = (ModuleDbContext)scope.GetRequiredService(registered.ContextType);
        var outbox = context.Set<OutboxEvent>();
        outbox.Add(OutboxEvent.Create(data, orderingKey, sequence, outbox.Local.Count, Activity.Current?.Id, clock.GetUtcNow()));
    }
}
