using Taxi.Shared.Primitives;

namespace Taxi.Shared.Tracking;

/// <summary>
/// The way of a driver between two moments, from the points that the server accepted. A point belongs to it when its moment
/// that counts is after the first moment, and not after the second one.
/// </summary>
public interface IDriverTraces
{
    /// <summary>
    /// How far the driver drove. The route service has 3 seconds for all of its questions. What it does not say by then is
    /// measured from place to place, so a service that is away fails nothing. Ask for it outside a transaction.
    /// </summary>
    Task<MeasuredDistance> MeasureAsync(Guid driverId, DateTimeOffset after, DateTimeOffset until, CancellationToken cancellationToken);

    /// <summary>
    /// The points themselves, in the order in which the phone measured them. They are the same before a compaction and after
    /// it. A place is a person's: give them only to staff who may see the way of a trip.
    /// </summary>
    Task<IReadOnlyList<TracedPoint>> ReadAsync(Guid driverId, DateTimeOffset after, DateTimeOffset until, CancellationToken cancellationToken);
}

/// <summary>A point of a way. It is no record, because a record writes itself into every log line that names it.</summary>
public sealed class TracedPoint
{
    /// <summary>To six decimals.</summary>
    public required GeoPoint Place { get; init; }

    /// <summary>The moment that counts, to the millisecond.</summary>
    public required DateTimeOffset At { get; init; }
}

/// <summary>What the measurement of a way saw. It has numbers and no place, so a record is right.</summary>
public sealed record MeasuredDistance
{
    /// <summary>The accepted points between the two moments. With none of them nothing was measured, and the metres are 0.</summary>
    public required int TracePoints { get; init; }

    /// <summary>The points that are left without false places and without the jumps of a vehicle that stands.</summary>
    public required int CleanedPoints { get; init; }

    /// <summary>Whether the way on the roads counts. If not, the cleaned points do.</summary>
    public required bool IsMatched { get; init; }

    /// <summary>The metres that count, rounded up.</summary>
    public int Metres => IsMatched ? MatchedMetres ?? 0 : CleanedMetres;

    /// <summary>The length of the way on the roads with its gaps, also when its confidence is too low. Null without a match.</summary>
    public int? MatchedMetres { get; init; }

    /// <summary>The way from cleaned point to cleaned point, with its gaps.</summary>
    public required int CleanedMetres { get; init; }

    /// <summary>What the route service says of its match, from 0 to 100. Null without a match.</summary>
    public int? MatchConfidence { get; init; }

    /// <summary>So many gaps are bridged in the metres that count.</summary>
    public required int BridgedGaps { get; init; }
}
