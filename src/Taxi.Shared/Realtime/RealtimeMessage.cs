using System.Text.Json;

namespace Taxi.Shared.Realtime;

/// <summary>
/// The body of the event that carries a message from the module that changes something to the channel. No
/// other code reads it. It is no record, because its data can be personal.
/// </summary>
public sealed class RealtimeMessage
{
    /// <summary>The one hub of the receiver.</summary>
    public required RealtimeHubs Hub { get; init; }

    /// <summary>The receiver within the hub.</summary>
    public required string Group { get; init; }

    public required string Type { get; init; }

    public required int Version { get; init; }

    public Guid? TripId { get; init; }

    public required long Sequence { get; init; }

    public required JsonElement Data { get; init; }

    /// <summary>What the client receives.</summary>
    /// <param name="eventId">The identifier, the same at every delivery.</param>
    /// <param name="occurredAt">When it happened.</param>
    public RealtimeEnvelope ToEnvelope(Guid eventId, DateTimeOffset occurredAt) => new()
    {
        EventId = eventId,
        Type = Type,
        Version = Version,
        OccurredAt = occurredAt,
        TripId = TripId,
        Sequence = Sequence,
        Data = Data,
    };
}

/// <summary>Gives the stored messages of all modules to the hubs. The module Messaging implements it.</summary>
public interface IRealtimeDelivery
{
    /// <summary>Called at least once for each message. A receiver without a connection is no failure.</summary>
    /// <param name="id">The identifier of the event, which the envelope keeps.</param>
    /// <param name="occurredAt">When the change was made.</param>
    /// <param name="message">The message.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    /// <returns>False when the channel carries nothing now. That is no failure, and the message comes again a little later.</returns>
    Task<bool> DeliverAsync(Guid id, DateTimeOffset occurredAt, RealtimeMessage message, CancellationToken cancellationToken);
}
