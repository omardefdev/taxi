using Taxi.Shared.Primitives;

namespace Taxi.Modules.Tracking.Application;

/// <summary>
/// The one entry for the points of a driver, whatever measured them. The path of the driver app is its only caller
/// today.
/// </summary>
internal interface ILocationIngest
{
    /// <summary>
    /// Judges the points, stores each one once, and uses the ones that count. No batch is refused for what its points
    /// are. It fails with <c>common.temporarily_unavailable</c> when the points could not be stored, and then none is.
    /// </summary>
    /// <remarks>It takes no token on purpose: a phone that hung up never hears that its points are stored, and sends them
    /// again as known ones, which move nothing. So what began goes to its end.</remarks>
    /// <param name="driverId">The account of the driver.</param>
    /// <param name="sentAt">When the batch was sent, by the clock of whatever measured the points.</param>
    /// <param name="points">Points in any order, with their form checked.</param>
    Task<LocationsReceived> ReceiveAsync(Guid driverId, DateTimeOffset sentAt, IReadOnlyCollection<MeasuredPoint> points);
}

/// <summary>A point as it was measured. It is no record, because a record writes itself into every log line that names it.</summary>
internal sealed class MeasuredPoint
{
    public required DateTimeOffset MeasuredAt { get; init; }

    public required GeoPoint Place { get; init; }

    public int? AccuracyMetres { get; init; }

    public double? SpeedMetresPerSecond { get; init; }

    public double? DirectionDegrees { get; init; }

    public required bool IsMock { get; init; }
}

/// <summary>What the server did with a batch. Every point of it is safe on the server.</summary>
/// <param name="NewPoints">The points that were stored now.</param>
/// <param name="KnownPoints">The points that the server had already, or that were in the batch twice.</param>
/// <param name="RefusedPoints">So many of the new points do not count, for example because another app made them up. They are stored too, so the app never sends them again.</param>
/// <param name="ClockAheadSeconds">By how many whole seconds the clock of the phone is ahead of the server, or behind it when the number is negative. It is null while the difference is no more than 30 seconds.</param>
internal sealed record LocationsReceived(int NewPoints, int KnownPoints, int RefusedPoints, long? ClockAheadSeconds);
