using Taxi.Modules.Tracking.Domain;

namespace Taxi.Modules.Tracking.Application;

/// <summary>
/// Reads the points of a driver between two moments, for the fare and for staff alike, from the raw points and from the
/// tracks. A point that stands in both is read once, also while a compaction works.
/// </summary>
internal interface ITraceStore
{
    /// <summary>
    /// The accepted points whose moment that counts is after the first moment and not after the second one, in the order of
    /// their measured times. The moments are compared to the millisecond. A track keeps neither the measured time nor the
    /// accuracy: a point from there has its moment that counts for the one, and the accuracy of a point that has none.
    /// </summary>
    Task<IReadOnlyList<TracePoint>> ReadAsync(Guid driverId, DateTimeOffset after, DateTimeOffset until, CancellationToken cancellationToken);
}
