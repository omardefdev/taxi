namespace Taxi.Shared.Events;

/// <summary>
/// The body of an event. An event that another module may handle has its record in
/// <c>Taxi.Shared</c>. A change of the body that is not a new optional property is a new event
/// with the next version.
/// </summary>
public interface IDomainEvent
{
    /// <summary>
    /// <c>&lt;module&gt;.&lt;entity&gt;.&lt;past verb&gt;.v&lt;n&gt;</c>, for example
    /// <c>trips.trip.accepted.v1</c>. The module is the one that publishes the event.
    /// </summary>
    static abstract string EventName { get; }
}
