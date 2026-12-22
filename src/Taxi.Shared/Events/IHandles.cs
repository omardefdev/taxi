namespace Taxi.Shared.Events;

/// <summary>
/// Handles one event. It can receive an event twice, so a second time must change nothing: a
/// handler that writes to the database is registered with the inbox of its module, which sees to
/// it. An exception means "again later", and it holds back the later events of the same key.
/// </summary>
public interface IHandles<T>
    where T : IDomainEvent
{
    Task HandleAsync(EventEnvelope<T> envelope, CancellationToken cancellationToken);
}
