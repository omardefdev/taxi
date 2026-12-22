namespace Taxi.Shared.Events;

/// <summary>An event as a handler receives it, docs/spec/02-conventions.md section 2.</summary>
/// <param name="EventId">UUID v7. The same event has the same identifier each time it is delivered.</param>
/// <param name="Type">The full name, with its version.</param>
/// <param name="Version">The version of the body.</param>
/// <param name="OccurredAt">When the change was made, in UTC.</param>
/// <param name="OrderingKey">What the event is about, for example the identifier of a trip.</param>
/// <param name="Sequence">The row version of that record. Events of one key arrive in this order.</param>
/// <param name="Data">The body.</param>
public sealed record EventEnvelope<T>(
    Guid EventId,
    string Type,
    int Version,
    DateTimeOffset OccurredAt,
    string OrderingKey,
    long Sequence,
    T Data)
    where T : IDomainEvent;
