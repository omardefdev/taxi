using Taxi.Shared.Requests;

namespace Taxi.Shared.Trips;

/// <summary>
/// Tells the other modules whether somebody is in a trip: a rider with a trip in an open state, and a driver
/// who holds one. The module Trips answers.
/// </summary>
public interface IOpenTrips
{
    Task<bool> HasOpenTripAsync(AccountKind kind, Guid accountId, CancellationToken cancellationToken);

    /// <summary>The trip that each of these drivers holds, in one question. Who holds none is not in the answer.</summary>
    Task<IReadOnlyDictionary<Guid, Guid>> FindHeldTripsAsync(IReadOnlyCollection<Guid> drivers, CancellationToken cancellationToken);
}
