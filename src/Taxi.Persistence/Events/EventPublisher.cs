using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Shared.Events;
using Taxi.Shared.Json;

namespace Taxi.Persistence.Events;

/// <summary>Adds an event to the outbox of the module that its name begins with.</summary>
internal sealed class EventPublisher(Outboxes outboxes) : IEventPublisher
{
    /// <inheritdoc />
    public void Publish<T>(T data, string orderingKey, long sequence)
        where T : IDomainEvent
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(orderingKey);
        outboxes.Add(T.EventName, JsonSerializer.Serialize(data, JsonRules.Options), orderingKey, sequence);
    }
}

/// <summary>The outboxes of the modules, in the scope of a change.</summary>
internal sealed class Outboxes(IServiceProvider scope, IEnumerable<ModuleContext> contexts, TimeProvider clock)
{
    /// <summary>Stores an event with the next save of the module that the name begins with.</summary>
    public void Add(string eventName, string body, string orderingKey, long sequence)
    {
        var module = EventName.Parse(eventName).Module;
        var registered = contexts.SingleOrDefault(context => ModuleSchema.Of(context.Module) == module)
            ?? throw new InvalidOperationException($"{eventName}: the module '{module}' has no database context.");

        // The scope has one context per module, so this is the one that holds the change.
        var context = (ModuleDbContext)scope.GetRequiredService(registered.ContextType);
        var outbox = context.Set<OutboxEvent>();
        outbox.Add(OutboxEvent.Create(eventName, body, orderingKey, sequence, outbox.Local.Count, clock.GetUtcNow()));
    }
}
