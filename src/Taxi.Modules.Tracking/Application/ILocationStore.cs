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

    /// <summary>The newest accepted point of each of these drivers: the one with the latest moment, and of two with one moment the one that was measured later.</summary>
    Task<IReadOnlyList<LocationPing>> FindNewestAsync(IReadOnlyCollection<Guid> drivers, CancellationToken cancellationToken);

    /// <summary>
    /// The nearest drivers around a point whose newest accepted point has its moment at the given time or later, each with
    /// that point. The distance is counted a little generously, so whoever asks measures it again.
    /// </summary>
    Task<IReadOnlyList<LocationPing>> FindNearAsync(
        GeoPoint point, int withinMetres, int most, DateTimeOffset since, CancellationToken cancellationToken);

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
