using System.Text.Json;
using Taxi.Shared.Json;
using Taxi.Shared.Realtime;

namespace Taxi.Modules.Messaging.Application.Realtime;

/// <summary>What the channel says of itself, to one connection.</summary>
internal sealed class ChannelNews(TimeProvider clock)
{
    /// <summary>The first message of a connection. It is about no record, so its sequence is 0.</summary>
    public RealtimeEnvelope Opened()
    {
        var now = clock.GetUtcNow();
        return new()
        {
            EventId = Guid.CreateVersion7(now),
            Type = ChannelOpened.EventType.Name,
            Version = ChannelOpened.EventType.Version,
            OccurredAt = now,
            TripId = null,
            Sequence = 0,
            Data = JsonSerializer.SerializeToElement(new ChannelOpened(), JsonRules.Options),
        };
    }
}
