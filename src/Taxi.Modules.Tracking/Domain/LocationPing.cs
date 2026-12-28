using Taxi.Shared.Primitives;

namespace Taxi.Modules.Tracking.Domain;

/// <summary>
/// One place of a driver at one time, as the phone measured it. The driver and the time are its key,
/// so the same point is never stored twice. It is no record, because a record writes itself into every
/// log line that names it.
/// </summary>
internal sealed class LocationPing
{
    public required Guid DriverId { get; init; }

    /// <summary>When the phone measured the place, with the clock that the phone uses for it.</summary>
    public required DateTimeOffset MeasuredAt { get; init; }

    public required GeoPoint Place { get; init; }

    /// <summary>The phone is within this distance of the place, or null when it did not say.</summary>
    public int? AccuracyMetres { get; init; }

    /// <summary>Null when the phone did not know it.</summary>
    public double? SpeedMetresPerSecond { get; init; }

    /// <summary>The direction of the movement, clockwise from north, or null when the phone did not know it.</summary>
    public double? DirectionDegrees { get; init; }

    /// <summary>Whether the phone says that another app made the place up.</summary>
    public required bool IsMock { get; init; }

    /// <summary>When the phone sent the batch, with the clock of the phone.</summary>
    public required DateTimeOffset SentAt { get; init; }

    /// <summary>When the batch arrived, with the clock of the server.</summary>
    public required DateTimeOffset ReceivedAt { get; init; }

    /// <summary>The moment that counts, by <see cref="PhoneClock.MomentOf"/>. Every reader that asks how old a point is takes it.</summary>
    public required DateTimeOffset CountsAt { get; init; }

    /// <summary>What the checks said of the point when it came for the first time.</summary>
    public PointVerdict Verdict { get; set; }
}
