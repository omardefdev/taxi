namespace Taxi.Shared.Realtime;

/// <summary>What a message is about, and its place among the messages about the same.</summary>
/// <param name="Key">Messages with the same key arrive in the order of their sequence.</param>
/// <param name="Sequence">
/// The row version of the record. A client drops a message that is older than the state it shows. Before
/// the save this is <c>record.RowVersion + 1</c>, the version that the save gives.
/// </param>
/// <param name="TripId">The trip, when the message is about one.</param>
public sealed record RealtimeSubject(string Key, long Sequence, Guid? TripId)
{
    public static RealtimeSubject Trip(Guid tripId, long sequence) => new($"trip {tripId}", sequence, tripId);

    /// <param name="kind">What the record is, for example <c>complaint</c>.</param>
    /// <param name="id">The record.</param>
    /// <param name="sequence">Its row version.</param>
    public static RealtimeSubject Record(string kind, Guid id, long sequence) => new($"{kind} {id}", sequence, TripId: null);
}
