using Taxi.Shared.Realtime;

namespace Taxi.Modules.Messaging.Application.Realtime;

/// <summary>The way to the clients of the hubs.</summary>
internal interface IHubs
{
    /// <summary>
    /// Sends to every open connection of a receiver. Without one it does nothing. The receiver is a group
    /// and no list of connections, so that several servers could share the work.
    /// </summary>
    Task SendAsync(RealtimeHubs hub, string group, RealtimeEnvelope envelope, CancellationToken cancellationToken);
}
