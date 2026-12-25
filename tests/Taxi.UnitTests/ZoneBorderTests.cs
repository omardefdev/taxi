using Taxi.Modules.Catalog.Domain;
using Taxi.Shared.Primitives;

namespace Taxi.UnitTests;

/// <summary>AC-14-h: each limit of a border at both of its ends, and the place of a crossing.</summary>
public class ZoneBorderTests
{
    private const double Lat = 36.2;
    private const double Lng = 37.1;

    /// <summary>One metre to the north, in degrees.</summary>
    private const double Metre = 1 / 111_195.08;

    [Theory]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(500, true)]
    [InlineData(501, false)]
    public void A_border_has_3_to_500_corners(int corners, bool isRight)
    {
        Assert.Equal(isRight ? null : new(BorderFaultKind.Corners), ZoneBorder.FaultOf(Ring(corners, metres: 5_000)));
    }

    [Theory]
    // The side is the one from the second corner to the third. A corner has six decimals, so 1 metre is 1.00 metre.
    [InlineData(0.9, false)]
    [InlineData(1.01, true)]
    [InlineData(49_990, true)]
    [InlineData(50_010, false)]
    public void A_side_is_1_metre_to_50_km_long(double metres, bool isRight)
    {
        GeoPoint[] corners = [new(Lat + (metres * Metre / 2), Lng), new(Lat, Lng + 0.1), new(Lat + (metres * Metre), Lng + 0.1)];

        Assert.Equal(metres, corners[1].MetresTo(corners[2]), tolerance: 0.1);
        Assert.Equal(isRight ? null : new(BorderFaultKind.Side, FirstCorner: 2), ZoneBorder.FaultOf(corners));
    }

    [Fact]
    public void Two_corners_at_one_place_are_too_near_or_touch()
    {
        GeoPoint a = new(36.2, 37.1), b = new(36.2, 37.2), c = new(36.3, 37.2), d = new(36.3, 37.1);

        Assert.Equal(new(BorderFaultKind.Side, FirstCorner: 2), ZoneBorder.FaultOf([a, b, b, c]));
        // The first corner written again at the end.
        Assert.Equal(new(BorderFaultKind.Side, FirstCorner: 5), ZoneBorder.FaultOf([a, b, c, d, a]));
        // Two pieces that meet in one corner.
        Assert.Equal(new(BorderFaultKind.Crossing, At: a), ZoneBorder.FaultOf([a, b, c, a, d, new(36.25, 37.05)]));
    }

    [Theory]
    [InlineData(499_000, true)]
    [InlineData(501_000, false)]
    public void The_farthest_corners_are_at_most_500_km_apart(double metres, bool isRight)
    {
        // A strip to the north with a corner every 45 km.
        var steps = Enumerable.Range(0, 13).Select(step => Lat - 4 + (Math.Min(step * 45_000, metres) * Metre)).ToList();
        GeoPoint[] corners = [.. steps.Select(lat => new GeoPoint(lat, Lng)), .. steps.Skip(1).SkipLast(1).Reverse().Select(lat => new GeoPoint(lat, Lng + 0.1))];

        Assert.Equal(isRight ? null : new(BorderFaultKind.Width), ZoneBorder.FaultOf(corners));
    }

    [Fact]
    public void A_border_does_not_go_over_the_edge_of_the_flat_sheet()
    {
        Assert.Equal(new(BorderFaultKind.Width), ZoneBorder.FaultOf([new(0, 179.9), new(0, -179.9), new(0.1, -179.9), new(0.1, 179.9)]));
        Assert.Equal(new(BorderFaultKind.Width), ZoneBorder.FaultOf([new(89.9, 0), new(89.9, 120), new(89.9, -120)]));
    }

    [Theory]
    // A square of about 31.6 metres.
    [InlineData(31.7, true)]
    [InlineData(31.5, false)]
    public void An_area_is_at_least_1000_square_metres(double metres, bool isRight)
    {
        var (north, east) = (metres * Metre, metres * Metre / Math.Cos(double.DegreesToRadians(Lat)));
        GeoPoint[] corners = [new(Lat, Lng), new(Lat, Lng + east), new(Lat + north, Lng + east), new(Lat + north, Lng)];

        Assert.Equal(metres * metres, ZoneBorder.SquareMetresOf(corners), tolerance: 5);
        Assert.Equal(isRight ? null : new(BorderFaultKind.Area), ZoneBorder.FaultOf(corners));
        Assert.Equal(isRight ? null : new(BorderFaultKind.Area), ZoneBorder.FaultOf([.. corners.Reverse()]));
    }

    public static TheoryData<string, double[], double[]?> Borders => new()
    {
        // Every pair is a latitude and a longitude, in hundredths of a degree. Then the place where it crosses.
        { "a square", [0, 0, 0, 10, 10, 10, 10, 0], null },
        { "a star with corners that go in", [0, 0, 3, 5, 0, 10, 5, 7, 10, 10, 7, 5, 10, 0, 5, 3], null },
        { "a corner in the middle of a side", [0, 0, 0, 5, 0, 10, 10, 10, 10, 0], null },
        { "two sides change places", [0, 0, 0, 10, 10, 0, 10, 10], [5, 5] },
        { "a side crosses the first one", [0, 0, 0, 10, 10, 10, -5, 5], [0, 6.666667] },
        { "a corner touches a side", [0, 0, 0, 10, 10, 10, 0, 5, 10, 0], [0, 5] },
        { "a corner touches another corner", [0, 0, 0, 10, 10, 10, 5, 5, 10, 0, 5, 5, 10, -10], [5, 5] },
        { "a side goes back on itself", [0, 0, 0, 10, 0, 5, 10, 5], [0, 10] },
        { "the last side goes back on the first", [0, 0, 0, 10, 10, 10, 0, -5], null },
        { "two sides lie on one piece", [0, 0, 0, 10, 10, 10, 10, 6, 0, 6, 0, 3, 10, 3, 10, 0], [0, 6] },
        { "all corners on one line", [0, 0, 5, 5, 10, 10], [10, 10] },
        { "four corners on one line", [0, 0, 0, 5, 0, 10, 0, 7], [0, 10] },
    };

    [Theory]
    [MemberData(nameof(Borders))]
    public void The_check_finds_the_place_of_a_crossing(string name, double[] parts, double[]? place)
    {
        var corners = parts.Chunk(2).Select(At).ToArray();
        var expected = place is null ? null : At(place);

        Assert.NotEmpty(name);
        Assert.Equal(expected, ZoneBorder.CrossingOf(corners));
        Assert.Equal(expected is null ? null : new(BorderFaultKind.Crossing, At: expected), ZoneBorder.FaultOf(corners));
        // Whichever corner is the first one, and whichever way round, the answer is the same.
        Assert.All(Enumerable.Range(0, corners.Length), first =>
        {
            GeoPoint[] turned = [.. corners.Skip(first), .. corners.Take(first)];
            Assert.Equal(expected is null, ZoneBorder.CrossingOf(turned) is null);
            Assert.Equal(expected is null, ZoneBorder.CrossingOf([.. turned.Reverse()]) is null);
        });
    }

    [Fact]
    public void One_last_decimal_decides_between_a_touch_and_none()
    {
        GeoPoint[] With(double lat) => [new(36.1, 37.1), new(36.1, 37.2), new(36.2, 37.2), new(lat, 37.15), new(36.2, 37.1)];

        Assert.Null(ZoneBorder.CrossingOf(With(36.100001)));
        Assert.Equal(new(36.1, 37.15), ZoneBorder.CrossingOf(With(36.1)));
        // The side from 36.2 and the one that leads down cross the first side at about a third.
        Assert.NotNull(ZoneBorder.CrossingOf(With(36.099999)));
    }

    [Fact]
    public void The_middle_of_several_areas_counts_a_larger_one_more()
    {
        GeoPoint west = new(36, 37), east = new(36, 38);

        Assert.Null(AreaMiddle.Of([]));
        Assert.Equal(west, AreaMiddle.Of([(west, 5)]));
        Assert.InRange(AreaMiddle.Of([(west, 5), (east, 5)])!.MetresTo(new(36, 37.5)), 0, 250);
        Assert.InRange(AreaMiddle.Of([(west, 30), (east, 10)])!.MetresTo(new(36, 37.25)), 0, 250);
        // Over the line where the longitude jumps.
        Assert.InRange(AreaMiddle.Of([(new(0, 179), 1), (new(0, -179), 1)])!.MetresTo(new(0, 180)), 0, 1);
    }

    /// <summary>Corners on a circle.</summary>
    private static GeoPoint[] Ring(int corners, double metres) =>
        [.. Enumerable.Range(0, corners).Select(index => index * 2 * Math.PI / corners).Select(turn => new GeoPoint(
            Lat + (metres * Metre * Math.Sin(turn)), Lng + (metres * Metre * Math.Cos(turn) / Math.Cos(double.DegreesToRadians(Lat)))))];

    private static GeoPoint At(double[] pair) => new(Lat + (pair[0] / 100), Lng + (pair[1] / 100));
}
