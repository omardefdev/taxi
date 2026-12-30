using Taxi.Shared.Primitives;
using Taxi.Shared.Tracking;

namespace Taxi.Shared.Trips;

/// <summary>
/// The way of a ride as staff see it (PLAN-21 section 3.14). It is no record, because it holds places. A ride that the version
/// before PLAN-21 ended has no numbers of a measurement.
/// </summary>
public sealed class StaffTripTrace
{
    public required DateTimeOffset StartedAt { get; init; }

    /// <summary>When the driver pressed, or when the end arrived.</summary>
    public required DateTimeOffset EndedAt { get; init; }

    /// <summary>
    /// The trace of the ride, in the order of the phone. It can have more points than <see cref="TracePoints"/> says: some may
    /// have arrived after the end, and the fare did not count them.
    /// </summary>
    public required IReadOnlyList<TracedPoint> Points { get; init; }

    public required Money EstimatedFare { get; init; }

    public required Money FinalFare { get; init; }

    /// <summary>Which distance counted.</summary>
    public required DistanceMethod Method { get; init; }

    /// <summary>The metres that counted.</summary>
    public required int Metres { get; init; }

    /// <summary>The way on the roads, also when it did not count. Null when the route service gave none.</summary>
    public required int? MatchedMetres { get; init; }

    /// <summary>The way between the cleaned points, also when it did not count. Null without a point.</summary>
    public required int? CleanedMetres { get; init; }

    /// <summary>What the route service said of its match, from 0 to 100.</summary>
    public required int? MatchConfidence { get; init; }

    /// <summary>So many points the ride had when it ended.</summary>
    public required int? TracePoints { get; init; }

    /// <summary>So many of them stayed after the cleaning.</summary>
    public required int? CleanedPoints { get; init; }

    /// <summary>So many gaps the metres that counted go through.</summary>
    public required int? BridgedGaps { get; init; }
}
