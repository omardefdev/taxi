using Taxi.Shared.Primitives;

namespace Taxi.Shared.Events;

/// <summary>
/// Publishes the events of a module. The event is stored with the next save of the database
/// context of this module, so it exists exactly when the change that caused it exists.
/// </summary>
public interface IEventPublisher
{
    /// <summary>Call it before the save, in the same scope as the change.</summary>
    /// <param name="data">The body.</param>
    /// <param name="orderingKey">Events with the same key are handled one after the other.</param>
    /// <param name="sequence">The place among the events of this key.</param>
    void Publish<T>(T data, string orderingKey, long sequence)
        where T : IDomainEvent;
}

/// <summary>The usual way to publish.</summary>
public static class EventPublisherExtensions
{
    /// <summary>
    /// Publishes a change of a record before it is saved. The sequence is the row version that the
    /// save gives to the record, so the events of a record follow its changes.
    /// </summary>
    public static void PublishChange<T>(this IEventPublisher publisher, T data, string orderingKey, IRowVersioned record)
        where T : IDomainEvent => publisher.Publish(data, orderingKey, record.RowVersion + 1);
}
