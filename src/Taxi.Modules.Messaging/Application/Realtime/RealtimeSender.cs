using System.Text.Json;
using Taxi.Shared.Json;
using Taxi.Shared.Realtime;

namespace Taxi.Modules.Messaging.Application.Realtime;

/// <summary>Sends a message in one of the two ways: through the outbox of its module, or to the hub at once.</summary>
internal sealed class RealtimeSender(IRealtimeOutbox outbox, IHubs hubs, RealtimeCatalog events, TimeProvider clock) : IRealtimeSender
{
    /// <inheritdoc />
    public void SendWithChange<T>(RealtimeReceiver receiver, RealtimeSubject subject, T data)
        where T : IRealtimeEvent
    {
        var type = events.Find<T>(receiver);
        if (type.HoldsSecret)
        {
            throw new InvalidOperationException($"{type.Name} holds a secret, and an event is stored. Send it at once.");
        }

        outbox.Add(type.Module, Describe(type, receiver, subject, data), subject.Key);
    }

    /// <inheritdoc />
    public Task SendNowAsync<T>(RealtimeReceiver receiver, RealtimeSubject subject, T data, CancellationToken cancellationToken)
        where T : IRealtimeEvent
    {
        var now = clock.GetUtcNow();
        return hubs.SendAsync(
            receiver.Hub,
            receiver.Group,
            Describe(events.Find<T>(receiver), receiver, subject, data).ToEnvelope(Guid.CreateVersion7(now), now),
            cancellationToken);
    }

    private static RealtimeMessage Describe<T>(RealtimeEventType type, RealtimeReceiver receiver, RealtimeSubject subject, T data) => new()
    {
        Hub = receiver.Hub,
        Group = receiver.Group,
        Type = type.Name,
        Version = type.Version,
        TripId = subject.TripId,
        Sequence = subject.Sequence,
        Data = JsonSerializer.SerializeToElement(data, JsonRules.Options),
    };
}
