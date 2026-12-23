using Taxi.Modules.Tracking.Domain;

namespace Taxi.Modules.Tracking.Application;

/// <summary>What the module keeps of the locations.</summary>
internal interface ILocationStore
{
    /// <summary>
    /// Stores the points that are not known yet, all of them or none. Two batches at the same moment
    /// never store a point twice.
    /// </summary>
    /// <returns>How many points were new.</returns>
    Task<int> AddAsync(IReadOnlyCollection<LocationPing> pings, CancellationToken cancellationToken);

    /// <summary>The arrivals of the points that a driver measured from one time to before another, in the order of their times.</summary>
    Task<IReadOnlyList<Arrival>> ArrivalsAsync(Guid driverId, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken);
}

/// <summary>What the report needs of a point. It has no place.</summary>
internal sealed record Arrival(DateTimeOffset MeasuredAt, DateTimeOffset ReceivedAt, bool IsMock);
