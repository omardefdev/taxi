namespace Taxi.Modules.Dispatch.Application;

/// <summary>
/// Lets the acceptances of one trip go one after the other (PLAN-18 section 3.8). It decides nothing: whoever gets no turn
/// in time goes on without it, and the trip says who won.
/// </summary>
internal interface ITripTurns
{
    Task<T> InTurnAsync<T>(Guid tripId, Func<Task<T>> work, CancellationToken cancellationToken);
}
