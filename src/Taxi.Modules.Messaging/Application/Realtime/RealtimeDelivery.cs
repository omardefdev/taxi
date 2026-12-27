using Taxi.Shared.Realtime;

namespace Taxi.Modules.Messaging.Application.Realtime;

/// <summary>Gives a stored message to its hub. While the channel carries nothing the message waits.</summary>
internal sealed class RealtimeDelivery(IHubs hubs) : IRealtimeDelivery
{
    /// <inheritdoc />
    public Task<bool> DeliverAsync(Guid id, DateTimeOffset occurredAt, RealtimeMessage message, CancellationToken cancellationToken) =>
        hubs.SendAsync(message.Hub, message.Group, message.ToEnvelope(id, occurredAt), cancellationToken);
}
