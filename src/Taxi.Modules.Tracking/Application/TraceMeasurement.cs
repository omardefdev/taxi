using Taxi.Modules.Tracking.Domain;
using Taxi.Shared.Maps;
using Taxi.Shared.Settings;
using Taxi.Shared.Tracking;

namespace Taxi.Modules.Tracking.Application;

/// <summary>
/// Measures the way of a driver (PLAN-21 sections 3.2 to 3.7): the trace, its cleaning, the match on the roads, the gaps,
/// and which of the two distances counts.
/// </summary>
internal sealed class TraceMeasurement(ITraceStore traces, IRoutes routes, ISettings settings, TimeProvider clock) : IDriverTraces
{
    /// <summary>All questions of one measurement to the route service have this time together.</summary>
    internal static readonly TimeSpan Patience = TimeSpan.FromSeconds(3);

    /// <summary>So many gaps get a route. The straight line counts for the others.</summary>
    private const int MostRoutes = 5;

    public async Task<MeasuredDistance> MeasureAsync(
        Guid driverId, DateTimeOffset after, DateTimeOffset until, CancellationToken cancellationToken)
    {
        var trace = await traces.ReadAsync(driverId, after, until, cancellationToken);
        var cleaned = CleanedTrace.Of(trace, await settings.GetAsync(TrackingSettings.MostSpeedKmh, cancellationToken));
        var points = cleaned.Points;
        if (points.Count < IRoutes.FewestPlaces)
        {
            return new() { TracePoints = trace.Count, CleanedPoints = points.Count, IsMatched = false, CleanedMetres = 0, BridgedGaps = 0 };
        }

        var least = await settings.GetAsync(TrackingSettings.LeastConfidence, cancellationToken);
        using var inTime = new CancellationTokenSource(Patience, clock);
        // The match has the same time by itself. When it does not come, that is a failure of the service, and an end of this
        // time would hide it.
        var match = await MatchAsync(cleaned, cancellationToken);
        var confidence = match is { Outcome: MatchOutcome.Matched } ? ConfidenceOf(match.Pieces) : (int?)null;
        var isMatched = confidence >= least;

        var cleanedGaps = cleaned.Gaps.Order().Select(end => new Way(end - 1, end)).ToList();
        var matchedGaps = confidence is null ? [] : WaysBetween(match!.Pieces, points.Count);
        var counted = isMatched ? matchedGaps : cleanedGaps;
        var roads = match is { Outcome: MatchOutcome.NotAvailable }
            ? []
            : await RoadsAsync(points, counted, inTime.Token, cancellationToken);

        var steps = Enumerable.Range(1, points.Count - 1).Where(end => !cleaned.Gaps.Contains(end)).Select(end => new Way(end - 1, end));
        return new()
        {
            TracePoints = trace.Count,
            CleanedPoints = points.Count,
            IsMatched = isMatched,
            MatchedMetres = confidence is null ? null : RoundUp(match!.Pieces.Sum(piece => piece.Metres) + matchedGaps.Sum(Length)),
            CleanedMetres = RoundUp(steps.Sum(Straight) + cleanedGaps.Sum(Length)),
            MatchConfidence = confidence,
            BridgedGaps = counted.Count,
        };

        double Straight(Way way) => points[way.From].Place.MetresTo(points[way.To].Place);

        double Length(Way way) => roads.TryGetValue(way, out var metres) ? metres : Straight(way);
    }

    public async Task<IReadOnlyList<TracedPoint>> ReadAsync(
        Guid driverId, DateTimeOffset after, DateTimeOffset until, CancellationToken cancellationToken) =>
        [
            .. (await traces.ReadAsync(driverId, after, until, cancellationToken))
                .Select(point => new TracedPoint { Place = point.Place, At = point.CountsAt }),
        ];

    /// <summary>Null when every point stands alone between two gaps. Then there is nothing to match.</summary>
    private async Task<MatchAnswer?> MatchAsync(CleanedTrace cleaned, CancellationToken cancellationToken) =>
        cleaned.Gaps.Count == cleaned.Points.Count - 1
            ? null
            : await routes.MatchAsync(
                [
                    .. cleaned.Points.Select((point, index) => new TracePlace
                    {
                        Place = point.Place,
                        Moment = point.MeasuredAt,
                        AccuracyMetres = point.AccuracyMetres,
                        AfterGap = cleaned.Gaps.Contains(index),
                    }),
                ],
                cancellationToken);

    /// <summary>The lowest one of the pieces, in whole percent and never rounded up: 49.9 percent are not 50.</summary>
    private static int ConfidenceOf(IReadOnlyList<MatchedPiece> pieces) =>
        (int)Math.Floor(Math.Round(pieces.Min(piece => piece.Confidence) * 100, 6));

    /// <summary>What the match left out: before its first piece, between two of them, and after the last one.</summary>
    private static List<Way> WaysBetween(IReadOnlyList<MatchedPiece> pieces, int places)
    {
        var (ways, at) = (new List<Way>(), 0);
        foreach (var piece in pieces)
        {
            Add(piece.First);
            at = piece.Last;
        }

        Add(places - 1);
        return ways;

        void Add(int next)
        {
            if (next > at)
            {
                ways.Add(new(at, next));
            }
        }
    }

    /// <summary>
    /// The way on the roads through the longest gaps. Where the straight line is long, it can be the farthest away from the
    /// way that was driven. A way that is not here in time is missing, and its straight line counts.
    /// </summary>
    private async Task<Dictionary<Way, int>> RoadsAsync(
        IReadOnlyList<TracePoint> points, IReadOnlyList<Way> ways, CancellationToken inTime, CancellationToken cancellationToken)
    {
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(inTime, cancellationToken);
        var asked = ways.OrderByDescending(way => points[way.From].Place.MetresTo(points[way.To].Place)).ThenBy(way => way.From).Take(MostRoutes);
        var found = await Task.WhenAll(asked.Select(async way => (Way: way, Route: await AskAsync(way))));
        return found.Where(one => one.Route is not null).ToDictionary(one => one.Way, one => one.Route!.DistanceMetres);

        async Task<Route?> AskAsync(Way way)
        {
            try
            {
                return (await routes.FindRouteAsync([points[way.From].Place, points[way.To].Place], ending.Token)).Route;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                // The match took a part of the time, so this says nothing of the service.
                return null;
            }
        }
    }

    private static int RoundUp(double metres) => (int)Math.Ceiling(metres);

    /// <summary>The numbers of the two points at the ends of a way.</summary>
    private readonly record struct Way(int From, int To);
}
