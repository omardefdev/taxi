using Taxi.Shared.Events;
using Taxi.Shared.Identity;

namespace Taxi.Modules.Messaging.Application.Realtime;

/// <summary>
/// Closes the connections of a session of an app as soon as this server learns that it has ended. When
/// another server learned of it, <see cref="SessionWatch"/> finds it.
/// </summary>
internal sealed class EndedSessions(OpenConnections connections) : IHandles<SessionEnded>
{
    public Task HandleAsync(EventEnvelope<SessionEnded> envelope, CancellationToken cancellationToken)
    {
        connections.CloseSession(envelope.Data.SessionId);
        return Task.CompletedTask;
    }
}
