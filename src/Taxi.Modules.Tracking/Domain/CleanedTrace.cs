using Taxi.Shared.Primitives;

namespace Taxi.Modules.Tracking.Domain;

/// <summary>
/// A trace without what is no movement of the vehicle (PLAN-21 section 3.3): without the places that no vehicle reaches, and
/// without the jumps of a vehicle that stands. It knows no database, no clock and no service.
/// </summary>
internal sealed class CleanedTrace
{
    /// <summary>A step is longer than this. The places of a phone jump so far while it stands.</summary>
    private const int ShortestStepMetres = 20;

    /// <summary>Nobody knows the way between two neighbours that are further apart.</summary>
    private static readonly TimeSpan LongestKnownTime = TimeSpan.FromSeconds(60);

    private CleanedTrace(IReadOnlyList<TracePoint> points, IReadOnlySet<int> gaps) => (Points, Gaps) = (points, gaps);

    /// <summary>The points between which the vehicle moved, in the order of their times. No two have the same second.</summary>
    public IReadOnlyList<TracePoint> Points { get; }

    /// <summary>The numbers of the points after a gap. The gap ends there, and begins at the point before.</summary>
    public IReadOnlySet<int> Gaps { get; }

    /// <param name="trace">Points in the order of their measured times.</param>
    /// <param name="mostSpeedKmh">No vehicle is faster than this.</param>
    public static CleanedTrace Of(IReadOnlyList<TracePoint> trace, int mostSpeedKmh)
    {
        var (points, gaps) = (new List<TracePoint>(), new HashSet<int>());
        TracePoint? neighbour = null;
        foreach (var point in LongestRow(trace, mostSpeedKmh))
        {
            if (points.Count == 0 || IsStep(points[^1], point))
            {
                // A vehicle that stood sent points all the time. So the neighbour in the trace says whether there is a gap,
                // and not the last step.
                if (neighbour is not null && point.MeasuredAt - neighbour.MeasuredAt > LongestKnownTime)
                {
                    gaps.Add(points.Count);
                }

                points.Add(point);
            }

            neighbour = point;
        }

        return new(points, gaps);
    }

    /// <summary>
    /// Farther than the last step could be wrong, and in a later second: the route service knows whole seconds, and leaves
    /// out two places that have the same one.
    /// </summary>
    private static bool IsStep(TracePoint last, TracePoint point) =>
        point.MeasuredAt.ToUnixTimeSeconds() > last.MeasuredAt.ToUnixTimeSeconds()
        && last.Place.MetresTo(point.Place) > Math.Max(ShortestStepMetres, last.AccuracyMetres);

    /// <summary>
    /// The longest row of points in which a vehicle reaches each one from the one before it. A false point stands alone, so
    /// it is in no long row, wherever it lies in the trace: neither its neighbours nor the first point have to be right.
    /// </summary>
    private static List<TracePoint> LongestRow(IReadOnlyList<TracePoint> trace, int mostSpeedKmh)
    {
        if (trace.Count == 0)
        {
            return [];
        }

        var spots = trace.Select(point => new Spot(point, mostSpeedKmh)).ToArray();
        // For each point the length of the longest row that ends with it, the point before it in that row, and the longest
        // row of all the points up to it.
        var (lengths, before, longest) = (new int[spots.Length], new int[spots.Length], new int[spots.Length]);
        var end = 0;
        for (var index = 0; index < spots.Length; index++)
        {
            var (length, link) = (1, -1);
            // Backwards, until no point can give a longer row. In a trace without a false point that is the first look.
            for (var other = index - 1; other >= 0 && longest[other] >= length; other--)
            {
                if (lengths[other] >= length && spots[other].Reaches(spots[index]))
                {
                    (length, link) = (lengths[other] + 1, other);
                }
            }

            (lengths[index], before[index]) = (length, link);
            longest[index] = index == 0 ? length : Math.Max(length, longest[index - 1]);
            if (length > lengths[end])
            {
                end = index;
            }
        }

        var row = new List<TracePoint>(lengths[end]);
        for (var index = end; index >= 0; index = before[index])
        {
            row.Add(trace[index]);
        }

        row.Reverse();
        return row;
    }

    /// <summary>
    /// A point in the space around the middle of the earth, in metres. A long trace with a jump compares each point with many
    /// others, and the straight line through the ball needs no function of an angle. Over 100 km it is a metre shorter.
    /// </summary>
    private readonly struct Spot
    {
        private const double KmhPerMetreInASecond = 3.6;

        private readonly double _x, _y, _z, _second, _accuracy, _speed;

        public Spot(TracePoint point, int mostSpeedKmh)
        {
            var (lat, lng) = (double.DegreesToRadians(point.Place.Lat), double.DegreesToRadians(point.Place.Lng));
            (_x, _y, _z) = (
                GeoPoint.EarthRadiusMetres * Math.Cos(lat) * Math.Cos(lng),
                GeoPoint.EarthRadiusMetres * Math.Cos(lat) * Math.Sin(lng),
                GeoPoint.EarthRadiusMetres * Math.Sin(lat));
            _second = (point.MeasuredAt - DateTimeOffset.UnixEpoch).TotalSeconds;
            (_accuracy, _speed) = (point.AccuracyMetres, mostSpeedKmh / KmhPerMetreInASecond);
        }

        /// <summary>The rule of <see cref="PointRules"/>: each point takes the metres of its accuracy away, and nearer than a second counts as one.</summary>
        public bool Reaches(in Spot later)
        {
            var (x, y, z) = (later._x - _x, later._y - _y, later._z - _z);
            var most = (_speed * Math.Max(1, later._second - _second)) + _accuracy + later._accuracy;
            return (x * x) + (y * y) + (z * z) <= most * most;
        }
    }
}
