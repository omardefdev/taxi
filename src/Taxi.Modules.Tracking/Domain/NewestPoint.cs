using Taxi.Shared.Primitives;

namespace Taxi.Modules.Tracking.Domain;

/// <summary>
/// The newest accepted point of a driver. It is no record, because a record writes itself into every log line that
/// names it.
/// </summary>
internal sealed class NewestPoint
{
    public required GeoPoint Place { get; init; }

    /// <summary>The moment that counts.</summary>
    public required DateTimeOffset CountsAt { get; init; }

    public required DateTimeOffset MeasuredAt { get; init; }

    public required int AccuracyMetres { get; init; }

    public double? SpeedMetresPerSecond { get; init; }

    public double? DirectionDegrees { get; init; }

    /// <summary>An accepted point as the newest one. It always names its accuracy.</summary>
    public static NewestPoint Of(LocationPing ping) => new()
    {
        Place = ping.Place,
        CountsAt = ping.CountsAt,
        MeasuredAt = ping.MeasuredAt,
        AccuracyMetres = ping.AccuracyMetres ?? throw new InvalidOperationException("An accepted point names its accuracy."),
        SpeedMetresPerSecond = ping.SpeedMetresPerSecond,
        DirectionDegrees = ping.DirectionDegrees,
    };
}
