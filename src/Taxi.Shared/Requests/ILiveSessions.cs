namespace Taxi.Shared.Requests;

/// <summary>
/// Says which sessions of the apps are alive, for something that stays open longer than the token that
/// opened it. The module Identity implements it.
/// </summary>
public interface ILiveSessions
{
    /// <summary>Those of the sessions that have not ended, all of them in one question.</summary>
    Task<IReadOnlySet<Guid>> FindLiveAsync(IReadOnlyCollection<Guid> sessionIds, CancellationToken cancellationToken);
}
