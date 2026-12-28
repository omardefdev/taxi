using Taxi.Modules.Dispatch.Domain;

namespace Taxi.Modules.Dispatch.Application;

/// <summary>The store of the wishes.</summary>
internal interface IDriverStates
{
    /// <summary>
    /// Runs a change of one driver in a transaction, and lets no other change of the same driver in between. Inside
    /// the transaction of a handler it uses that one.
    /// </summary>
    Task<T> InTurnAsync<T>(Guid driverId, Func<Task<T>> change, CancellationToken cancellationToken);

    /// <summary>The state as it is, or null for a driver who was never online. What is changed on it is not saved.</summary>
    Task<DriverState?> ReadAsync(Guid driverId, CancellationToken cancellationToken);

    /// <summary>The state for a change, or null for a driver who was never online.</summary>
    Task<DriverState?> LoadAsync(Guid driverId, CancellationToken cancellationToken);

    /// <summary>Everybody who is online. What is changed on them is not saved.</summary>
    Task<IReadOnlyList<DriverState>> ListOnlineAsync(CancellationToken cancellationToken);

    /// <summary>Those of these drivers who are online. What is changed on them is not saved.</summary>
    Task<IReadOnlyList<DriverState>> ListOnlineAsync(IReadOnlyCollection<Guid> drivers, CancellationToken cancellationToken);

    void Add(DriverState state);

    void Add(WishChange change);

    Task SaveAsync(CancellationToken cancellationToken);
}
