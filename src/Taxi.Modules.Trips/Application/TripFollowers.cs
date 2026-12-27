using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Application;

/// <summary>Tells the module Tracking which rider may see a driver now (F-07 BR-4).</summary>
internal sealed class TripFollowers(ITripStore store) : ITripFollowers
{
    public Task<TripFollower?> FindAsync(Guid driverId, CancellationToken cancellationToken) =>
        store.FindFollowerAsync(driverId, cancellationToken);
}
