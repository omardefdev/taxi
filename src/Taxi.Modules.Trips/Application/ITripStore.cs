using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Application;

/// <summary>Keeps the trips and their events. What it adds and changes is stored by <see cref="TrySaveAsync"/>.</summary>
internal interface ITripStore
{
    /// <summary>Runs a piece of work in the transaction that is open, or in a new one. An exception takes everything back.</summary>
    Task<T> InTransactionAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken);

    /// <summary>A trip to look at, or null.</summary>
    Task<Trip?> ReadAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>A trip to change, or null.</summary>
    Task<Trip?> LoadAsync(Guid id, CancellationToken cancellationToken);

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

    /// <summary>The drivers who gave a trip back.</summary>
    Task<IReadOnlyList<Guid>> ListGaveBackAsync(Guid tripId, CancellationToken cancellationToken);
}
