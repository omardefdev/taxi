using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Application;

/// <summary>What the round for silent drivers needs of a trip.</summary>
/// <param name="Id">The trip.</param>
/// <param name="DriverId">Who holds it.</param>
/// <param name="AcceptedAt">When he took it.</param>
/// <param name="Minutes">How long he may be silent.</param>
/// <param name="IsNoted">Whether staff were told of a silence that goes on.</param>
internal sealed record FollowedTrip(Guid Id, Guid DriverId, DateTimeOffset AcceptedAt, int Minutes, bool IsNoted);

/// <summary>Keeps the trips and their events. What it adds and changes is stored by <see cref="TrySaveAsync"/>.</summary>
internal interface ITripStore
{
    /// <summary>Runs a piece of work in the transaction that is open, or in a new one. An exception takes everything back.</summary>
    Task<T> InTransactionAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken);

    /// <summary>A trip to look at, or null.</summary>
    Task<Trip?> ReadAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>A trip to change, or null.</summary>
    Task<Trip?> LoadAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// A trip to change that nobody else changes before the transaction ends, or null. It waits for whoever holds the trip.
    /// </summary>
    Task<Trip?> LockAsync(Guid id, CancellationToken cancellationToken);

    void Add(Trip trip);

    void Add(TripEvent written);

    /// <summary>
    /// Saves on the condition that the state and the version of every changed trip are still the ones that were
    /// read. False says that somebody else was faster. Then nothing is saved, and a trip is read anew.
    /// </summary>
    /// <remarks>
    /// The two guards of the database end it with <c>trips.estimate_used</c>, and with
    /// <see cref="AcceptRefusedException"/> for a driver who holds another trip.
    /// </remarks>
    Task<bool> TrySaveAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Saves what was changed on a trip that this transaction holds, by <see cref="LockAsync"/> or by a change that was saved
    /// before. Nobody can be faster there.
    /// </summary>
    Task SaveHeldAsync(CancellationToken cancellationToken);

    /// <summary>Makes the requests of one rider wait for each other until the transaction ends.</summary>
    Task WaitForTurnAsync(Guid riderId, CancellationToken cancellationToken);

    /// <summary>So many open trips a rider has.</summary>
    Task<int> CountOpenAsync(Guid riderId, CancellationToken cancellationToken);

    /// <summary>When a rider requested the last trips after a moment, the newest first.</summary>
    Task<IReadOnlyList<DateTimeOffset>> ListRequestsAsync(Guid riderId, DateTimeOffset after, int most, CancellationToken cancellationToken);

    Task<bool> IsEstimateUsedAsync(Guid estimateId, CancellationToken cancellationToken);

    /// <summary>The open trips of a rider, or the trip that a driver holds, the newest first.</summary>
    Task<IReadOnlyList<Trip>> ListCurrentAsync(TripActor party, CancellationToken cancellationToken);

    /// <summary>Whether a driver holds a trip.</summary>
    Task<bool> HoldsTripAsync(Guid driverId, CancellationToken cancellationToken);

    /// <summary>The trip that each of these drivers holds. Who holds none is not in the answer.</summary>
    Task<IReadOnlyDictionary<Guid, Guid>> FindHeldTripsAsync(IReadOnlyCollection<Guid> drivers, CancellationToken cancellationToken);

    /// <summary>Whether a rider has a trip in an open state.</summary>
    Task<bool> HasOpenTripAsync(Guid riderId, CancellationToken cancellationToken);

    /// <summary>Whether a trip in any state names a service type.</summary>
    Task<bool> NamesServiceTypeAsync(Guid serviceTypeId, CancellationToken cancellationToken);

    /// <summary>Whether a trip in any state names a vehicle, or a trip event does: a driver gave that trip back.</summary>
    Task<bool> NamesVehicleAsync(Guid vehicleId, CancellationToken cancellationToken);

    /// <summary>
    /// The trips that wait for their payment longer than their own minutes and have no note of it, the oldest
    /// first, and only so many.
    /// </summary>
    Task<IReadOnlyList<Guid>> ListLatePaymentsAsync(DateTimeOffset now, int most, CancellationToken cancellationToken);

    /// <summary>The trip of a driver whose rider sees him on the map now, or null.</summary>
    Task<TripFollower?> FindFollowerAsync(Guid driverId, CancellationToken cancellationToken);

    /// <summary>Every trip whose driver should send his place now.</summary>
    Task<IReadOnlyList<FollowedTrip>> ListFollowedAsync(CancellationToken cancellationToken);

    /// <summary>The ended trips of a rider before a trip, the newest first, and only so many.</summary>
    Task<IReadOnlyList<PastTrip>> ListPastOfRiderAsync(
        Guid riderId, Guid? before, int most, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>The trips that a driver held at their end.</summary>
    Task<IReadOnlyList<PastTrip>> ListPastOfDriverAsync(Guid driverId, Guid? before, int most, CancellationToken cancellationToken);

    /// <summary>The trips that a driver gave back, without their places.</summary>
    Task<IReadOnlyList<PastTrip>> ListGivenBackAsync(Guid driverId, Guid? before, int most, CancellationToken cancellationToken);

    /// <summary>The drivers who gave a trip back.</summary>
    Task<IReadOnlyList<Guid>> ListGaveBackAsync(Guid tripId, CancellationToken cancellationToken);
}
