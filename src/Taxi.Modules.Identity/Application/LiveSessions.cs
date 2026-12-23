using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Application;

/// <summary>
/// The sessions of the apps for whoever keeps something open for them. A session that nobody renewed in
/// time is over as well, although no step has ended it.
/// </summary>
internal sealed class LiveSessions(ISessionStore store, TimeProvider clock) : ILiveSessions
{
    public Task<IReadOnlySet<Guid>> FindLiveAsync(IReadOnlyCollection<Guid> sessionIds, CancellationToken cancellationToken) =>
        store.FindLiveAsync(sessionIds, clock.GetUtcNow(), cancellationToken);
}
