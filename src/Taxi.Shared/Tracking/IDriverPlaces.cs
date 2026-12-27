using Taxi.Shared.Primitives;

namespace Taxi.Shared.Tracking;

/// <summary>
/// Tells where one driver is, for a rule of another module. The place is one of a person: write it into no log, no
/// event and no audit entry, and show it to nobody but the rider of his trip. Both answers come from the points that
/// the server accepted, and they are the same while the fast store is away.
/// </summary>
public interface IDriverPlaces
{
    /// <summary>
    /// The newest place of a driver while its moment is not older than 60 seconds, or null. A mock location counts
    /// here exactly while <c>cfg.security.mock_location_block</c> is off.
    /// </summary>
    Task<GeoPoint?> FindNewestAsync(Guid driverId, CancellationToken cancellationToken);

    /// <summary>The newest place of a driver, however old it is, or null when he never sent one that counts.</summary>
    Task<DriverPlace?> FindLastAsync(Guid driverId, CancellationToken cancellationToken);
}

/// <summary>A place of a driver. It is no record, because a record writes itself into every log line that names it.</summary>
public sealed class DriverPlace
{
    public required GeoPoint Place { get; init; }

    /// <summary>The moment that counts for the place, by the clock of the server.</summary>
    public required DateTimeOffset At { get; init; }
}
