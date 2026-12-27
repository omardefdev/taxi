using Taxi.Shared.Primitives;

namespace Taxi.Shared.Tracking;

/// <summary>
/// Tells where a driver is now, for a rule of another module. The place is one of a person: write it into no
/// log, no event and no answer.
/// </summary>
public interface IDriverPlaces
{
    /// <summary>
    /// The newest place of a driver, or null when none is fresh. A place is fresh when it was measured and
    /// arrived in the last 60 seconds. A mock location does not count.
    /// </summary>
    Task<GeoPoint?> FindNewestAsync(Guid driverId, CancellationToken cancellationToken);
}
