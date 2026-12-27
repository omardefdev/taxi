using Taxi.Modules.Tracking.Domain;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Tracking.Application;

/// <summary>What the module keeps of the locations.</summary>
internal interface ILocationStore
{
    /// <summary>
    /// Stores the points that are not known yet, all of them or none. Two groups at the same moment
    /// never store a point twice.
    /// </summary>
    /// <returns>The keys of the points that were new.</returns>
    Task<IReadOnlyList<PingKey>> AddAsync(IReadOnlyCollection<LocationPing> pings, CancellationToken cancellationToken);

    /// <summary>
    /// The newest place of a driver among the points that are no mock location and whose age at this moment is
    /// at most the given one. Null when there is none.
    /// </summary>
    /// <remarks>
    /// The age is the time since the arrival and, before that, the time that the phone kept the point. Both ends
    /// of each part are read from one clock, so a phone with a wrong clock does not change the age.
    /// </remarks>
    Task<GeoPoint?> FindNewestAsync(Guid driverId, DateTimeOffset now, TimeSpan oldest, CancellationToken cancellationToken);

    /// <summary>The arrivals of the points that a driver measured from one time to before another, in the order of their times.</summary>
    Task<IReadOnlyList<Arrival>> ArrivalsAsync(Guid driverId, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken);
}

/// <summary>What makes a point one point: its driver, and the time of its measurement in the microseconds of the database.</summary>
internal sealed record PingKey(Guid DriverId, DateTimeOffset MeasuredAt)
{
    public static PingKey Of(LocationPing ping) => new(ping.DriverId, ping.MeasuredAt);
}

/// <summary>What the report needs of a point. It has no place.</summary>
internal sealed record Arrival(DateTimeOffset MeasuredAt, DateTimeOffset ReceivedAt, bool IsMock, PointVerdict Verdict);
