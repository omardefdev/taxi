using System.Text.Json;

namespace Taxi.Shared.Realtime;

/// <summary>
/// What a client receives, docs/spec/02-conventions.md section 2. It is no record, because a record would
/// write the data into a log line that names it.
/// </summary>
public sealed class RealtimeEnvelope
{
    /// <summary>UUID v7. The same message has the same identifier each time it is delivered.</summary>
    public required Guid EventId { get; init; }

    /// <summary>The name of the event. A client ignores one that it does not know.</summary>
    public required string Type { get; init; }

    /// <summary>The version of the data. A client ignores one that is newer than it knows.</summary>
    public required int Version { get; init; }

    /// <summary>When it happened, in UTC.</summary>
    public required DateTimeOffset OccurredAt { get; init; }

    /// <summary>The trip, when there is one.</summary>
    public required Guid? TripId { get; init; }

    /// <summary>The row version of the trip, or of the other record that the event is about.</summary>
    public required long Sequence { get; init; }

    /// <summary>The body of the event.</summary>
    public required JsonElement Data { get; init; }
}
