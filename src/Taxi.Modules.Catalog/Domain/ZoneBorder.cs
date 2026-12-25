using Taxi.Shared.Primitives;

namespace Taxi.Modules.Catalog.Domain;

/// <summary>
/// Which borders a zone can have (PLAN-14 section 3.3). It looks at a border on a flat sheet, as a person
/// who draws one does. The limits keep a zone small enough that the earth says the same.
/// </summary>
internal static class ZoneBorder
{
    public const int FewestCorners = GeoPolygon.FewestCorners;
    public const int MostCorners = 500;

    public const double ShortestSideMetres = 1;

    /// <summary>
    /// The database takes the short way on the earth between two corners, and the map a straight line on the
    /// sheet. On 50 km they are up to 39 metres apart, and on 500 km more than 4 km.
    /// </summary>
    public const double LongestSideMetres = 50_000;

    public const double LargestWidthMetres = 500_000;

    public const double SmallestSquareMetres = 1_000;

    // The middle radius of the earth, as in GeoPoint.
    private const double EarthRadiusMetres = 6_371_008.8;

    /// <summary>The first thing that is wrong with these corners, or null for a border that a zone can have.</summary>
    public static BorderFault? FaultOf(IReadOnlyList<GeoPoint> corners)
    {
        // The number comes first: the other questions take the more time the more corners there are.
        if (corners.Count is < FewestCorners or > MostCorners)
        {
            return new(BorderFaultKind.Corners);
        }

        for (var index = 0; index < corners.Count; index++)
        {
            var side = corners[index].MetresTo(corners[(index + 1) % corners.Count]);
            if (side is < ShortestSideMetres or > LongestSideMetres)
            {
                return new(BorderFaultKind.Side, FirstCorner: index + 1);
            }
        }

        return IsTooWide(corners) ? new(BorderFaultKind.Width)
            : CrossingOf(corners) is { } place ? new(BorderFaultKind.Crossing, At: place)
            : SquareMetresOf(corners) < SmallestSquareMetres ? new(BorderFaultKind.Area)
            : null;
    }

    /// <summary>
    /// The first place where the border crosses or touches itself, or null. The corners are whole numbers
    /// here, so the answer never depends on how a number is rounded. Only the place is.
    /// </summary>
    internal static GeoPoint? CrossingOf(IReadOnlyList<GeoPoint> corners)
    {
        var points = corners.Select(corner => new Corner(corner)).ToArray();
        for (var one = 0; one < points.Length; one++)
        {
            var (start, end) = (points[one], points[(one + 1) % points.Length]);
            var next = points[(one + 2) % points.Length];
            // Two sides that follow each other share a corner. They touch elsewhere only when the second one goes back.
            if (Turn(start, end, next) == 0 && Along(end, start, next) > 0)
            {
                return end.Place;
            }

            for (var other = one + 2; other < points.Length; other++)
            {
                // The last side and the first one follow each other too.
                if ((other + 1) % points.Length != one
                    && MeetingOf(start, end, points[other], points[(other + 1) % points.Length]) is { } place)
                {
                    return place;
                }
            }
        }

        return null;
    }

    /// <summary>The area on a ball. It is less than one percent away from what the database says.</summary>
    internal static double SquareMetresOf(IReadOnlyList<GeoPoint> corners)
    {
        var sum = 0d;
        for (var index = 0; index < corners.Count; index++)
        {
            var (one, next) = (corners[index], corners[(index + 1) % corners.Count]);
            sum += double.DegreesToRadians(next.Lng - one.Lng)
                * (2 + Math.Sin(double.DegreesToRadians(one.Lat)) + Math.Sin(double.DegreesToRadians(next.Lat)));
        }

        return Math.Abs(sum) * EarthRadiusMetres * EarthRadiusMetres / 2;
    }

    /// <summary>
    /// Whether two corners are too far from each other. Two of them on both sides of the line where the
    /// longitude jumps from 180 to -180 count as far: there the flat sheet has its edge.
    /// </summary>
    private static bool IsTooWide(IReadOnlyList<GeoPoint> corners) => corners
        .Where((one, index) => corners.Skip(index + 1)
            .Any(other => one.MetresTo(other) > LargestWidthMetres || Math.Abs(one.Lng - other.Lng) > 180))
        .Any();

    /// <summary>Where two sides that share no corner meet, or null.</summary>
    private static GeoPoint? MeetingOf(Corner a, Corner b, Corner c, Corner d)
    {
        // On which side of the one line the two ends of the other one lie.
        var (first, second) = (Math.Sign(Turn(a, b, c)), Math.Sign(Turn(a, b, d)));
        var (third, fourth) = (Math.Sign(Turn(c, d, a)), Math.Sign(Turn(c, d, b)));
        if (first * second < 0 && third * fourth < 0)
        {
            var part = (double)Turn(c, d, a) / (Turn(c, d, a) - Turn(c, d, b));
            return new((a.Lat + (part * (b.Lat - a.Lat))) / Corner.Parts, (a.Lng + (part * (b.Lng - a.Lng))) / Corner.Parts);
        }

        return first == 0 && IsBetween(a, b, c) ? c.Place
            : second == 0 && IsBetween(a, b, d) ? d.Place
            : third == 0 && IsBetween(c, d, a) ? a.Place
            : fourth == 0 && IsBetween(c, d, b) ? b.Place
            : null;
    }

    /// <summary>Above zero when the way from the first over the second to the third turns left, and 0 on one line.</summary>
    private static long Turn(Corner one, Corner two, Corner three) =>
        ((two.Lng - one.Lng) * (three.Lat - one.Lat)) - ((two.Lat - one.Lat) * (three.Lng - one.Lng));

    /// <summary>Above zero when both lie in the same direction from the middle one.</summary>
    private static long Along(Corner middle, Corner one, Corner other) =>
        ((one.Lng - middle.Lng) * (other.Lng - middle.Lng)) + ((one.Lat - middle.Lat) * (other.Lat - middle.Lat));

    /// <summary>For three corners on one line: whether the third lies between the two, or on one of them.</summary>
    private static bool IsBetween(Corner one, Corner two, Corner three) => Along(three, one, two) <= 0;

    /// <summary>A corner as whole numbers of its last decimal. The largest product stays far below the end of a long.</summary>
    private readonly record struct Corner(long Lat, long Lng, GeoPoint Place)
    {
        public const double Parts = 1_000_000;

        public Corner(GeoPoint place)
            : this((long)Math.Round(place.Lat * Parts), (long)Math.Round(place.Lng * Parts), place)
        {
        }
    }
}

/// <summary>What is wrong with a border.</summary>
/// <param name="Kind">Which rule it breaks.</param>
/// <param name="FirstCorner">For a side: the number of its first corner. The first corner of a border is 1.</param>
/// <param name="At">For a crossing: its place.</param>
internal sealed record BorderFault(BorderFaultKind Kind, int? FirstCorner = null, GeoPoint? At = null);

/// <summary>The rules, in the order in which they are checked.</summary>
internal enum BorderFaultKind
{
    /// <summary>Too few or too many corners.</summary>
    Corners,

    /// <summary>Two corners that follow each other are too near or too far.</summary>
    Side,

    /// <summary>Two corners are too far from each other.</summary>
    Width,

    /// <summary>It crosses or touches itself.</summary>
    Crossing,

    /// <summary>The area is too small.</summary>
    Area,
}
