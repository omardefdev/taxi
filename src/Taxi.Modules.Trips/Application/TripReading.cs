using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Application;

/// <summary>Shows a trip to its parties (PLAN-16 section 3.7). For everybody else it does not exist.</summary>
internal sealed class TripReading(ITripStore store)
{
    public async Task<Trip> GetAsync(Guid tripId, TripActor reader, CancellationToken cancellationToken) =>
        await store.ReadAsync(tripId, cancellationToken) is { } trip && trip.IsParty(reader) ? trip : throw new AppException(CommonErrors.NotFound);

    /// <summary>The open trips of a rider, or the trip that a driver holds, the newest first.</summary>
    public Task<IReadOnlyList<Trip>> ListCurrentAsync(TripActor reader, CancellationToken cancellationToken) =>
        store.ListCurrentAsync(reader, cancellationToken);
}
