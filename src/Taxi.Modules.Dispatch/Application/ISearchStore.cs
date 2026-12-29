using Taxi.Modules.Dispatch.Domain;

namespace Taxi.Modules.Dispatch.Application;

/// <summary>
/// Keeps the searches and their offers. Whoever changes an offer holds its search, and takes the turns of the drivers
/// before that when the change needs them. So nobody waits for somebody who waits for him.
/// </summary>
internal interface ISearchStore
{
    /// <summary>Runs a piece of work in the transaction that is open, or in a new one. An exception takes everything back.</summary>
    Task<T> InTransactionAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken);

    /// <summary>
    /// Waits for the turns of these drivers, always in one order. Until the end of the transaction no other change of
    /// their wish comes in between, and nobody else sends them an offer.
    /// </summary>
    Task WaitForTurnsAsync(IReadOnlyCollection<Guid> drivers, CancellationToken cancellationToken);

    /// <summary>The searches for which a round has something to do, the oldest first.</summary>
    Task<IReadOnlyList<Guid>> ListDueAsync(DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>A search to look at, or null.</summary>
    Task<Search?> ReadAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The running search of a trip to look at, or null.</summary>
    Task<Search?> ReadRunningAsync(Guid tripId, CancellationToken cancellationToken);

    /// <summary>Whether the trip has a search of this version, running or not.</summary>
    Task<bool> HasSearchAsync(Guid tripId, long tripVersion, CancellationToken cancellationToken);

    /// <summary>A search for a change. Nobody else changes it or its offers until the end of the transaction.</summary>
    Task<Search> LockAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The newest search of a trip that began before a version of the trip, for a change, or null.</summary>
    Task<Search?> LockLastBeforeAsync(Guid tripId, long tripVersion, CancellationToken cancellationToken);

    /// <summary>
    /// Raises the version of a search with the next save, although only its offers change. Whoever read the search before
    /// then knows that what he read is old.
    /// </summary>
    void Touch(Search search);

    void Add(Search search);

    void Add(TripOffer offer);

    /// <summary>An offer to look at, or null.</summary>
    Task<TripOffer?> ReadOfferAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>An offer for a change. Its search is locked before.</summary>
    Task<TripOffer> LoadOfferAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The open offers of a search, to look at.</summary>
    Task<IReadOnlyList<TripOffer>> ListOpenAsync(Guid searchId, CancellationToken cancellationToken);

    /// <summary>The open offers of a search for a change. The search is locked before.</summary>
    Task<IReadOnlyList<TripOffer>> LoadOpenAsync(Guid searchId, CancellationToken cancellationToken);

    /// <summary>The last offer of a driver in a search for a change, or null. The search is locked before.</summary>
    Task<TripOffer?> LoadLastAsync(Guid searchId, Guid driverId, CancellationToken cancellationToken);

    /// <summary>The last offer of a trip that a driver got, in any of its searches, or null.</summary>
    Task<Guid?> FindLastOfferAsync(Guid tripId, Guid driverId, CancellationToken cancellationToken);

    /// <summary>The offer of a driver without a result, or null. Its deadline may have passed.</summary>
    Task<TripOffer?> ReadOpenOfAsync(Guid driverId, CancellationToken cancellationToken);

    /// <summary>The drivers who rejected an offer of a trip or let one end.</summary>
    Task<IReadOnlyList<Guid>> ListRefusedAsync(Guid tripId, CancellationToken cancellationToken);

    /// <summary>Those of these drivers who have an offer without a result.</summary>
    Task<IReadOnlySet<Guid>> FindWithOpenOfferAsync(IReadOnlyCollection<Guid> drivers, CancellationToken cancellationToken);

    /// <summary>
    /// Those of these drivers who are online, have no offer without a result, and have won no trip after the moment at
    /// which the other modules were asked. It counts in the turns of the drivers.
    /// </summary>
    Task<IReadOnlySet<Guid>> FindReadyAsync(IReadOnlyCollection<Guid> drivers, DateTimeOffset asked, CancellationToken cancellationToken);

    /// <summary>Notes at once that the card of an offer was read. The first note of an offer stays.</summary>
    Task NoteReceiptAsync(OfferReceipt receipt, CancellationToken cancellationToken);

    /// <summary>Whether the card of an offer was read.</summary>
    Task<bool> HasReceiptAsync(Guid offerId, CancellationToken cancellationToken);

    /// <summary>Whether an offer names a vehicle.</summary>
    Task<bool> NamesVehicleAsync(Guid vehicleId, CancellationToken cancellationToken);

    Task SaveAsync(CancellationToken cancellationToken);
}
