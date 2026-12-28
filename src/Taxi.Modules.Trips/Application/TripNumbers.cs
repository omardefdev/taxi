using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Application;

/// <summary>Tells the other modules the number of a trip.</summary>
internal sealed class TripNumbers(ITripStore store) : ITripNumbers
{
    public async Task<long?> FindAsync(Guid tripId, CancellationToken cancellationToken) =>
        (await store.ReadAsync(tripId, cancellationToken))?.Number;
}
