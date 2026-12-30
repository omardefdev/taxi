using Taxi.Shared.Primitives;

namespace Taxi.Modules.Tracking.Domain;

/// <summary>
/// One accepted point of a trace. It is no record, because a record writes itself into every log line that names it.
/// </summary>
internal sealed class TracePoint
{
    /// <summary>The accuracy of a point whose own one nobody kept.</summary>
    public const int UnknownAccuracyMetres = 20;

    public required GeoPoint Place { get; init; }

    /// <summary>The moment that counts, to the millisecond.</summary>
    public required DateTimeOffset CountsAt { get; init; }

    /// <summary>
    /// When the phone measured it, by its own clock. Between two points this clock says best how long the vehicle took,
    /// because no network stands in between.
    /// </summary>
    public required DateTimeOffset MeasuredAt { get; init; }

    public required int AccuracyMetres { get; init; }
}
