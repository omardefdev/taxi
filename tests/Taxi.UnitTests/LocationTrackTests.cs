using System.Globalization;
using Taxi.Modules.Tracking.Domain;
using Taxi.Shared.Primitives;

namespace Taxi.UnitTests;

/// <summary>AC-21-o: the form of a track, and the comparison before a point may go. The places are chosen by the test.</summary>
public class LocationTrackTests
{
    private static readonly Guid Driver = Guid.Parse("0197a000-0000-7000-8000-000000000001");

    private static readonly DateTimeOffset Hour = new(2027, 1, 12, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Every_verdict_with_and_without_the_mark_of_a_mock_comes_back()
    {
        var points = from round in Enumerable.Range(0, 3)
                     from verdict in Enum.GetValues<PointVerdict>()
                     from isMock in (bool[])[false, true, true]
                     select (verdict, isMock);

        AssertComesBack([.. points.Select((point, number) => Point(number * 5000, 33.5, 36.3, point.verdict, point.isMock))]);
    }

    [Fact]
    public void The_edges_of_the_earth_come_back_also_beside_each_other() => AssertComesBack(
    [
        Point(0, 90, 180), Point(1000, -90, -180), Point(2000, 90, -180), Point(3000, -90, 180), Point(4000, 0, 0), Point(5000, -0.000001, 0.000001),
        Point(6000, 89.999999, -179.999999), Point(6001, 90, 180),
    ]);

    [Theory]
    [InlineData(0)]
    [InlineData(1_234_567)]
    [InlineData(3_599_999)]
    public void One_point_comes_back(int milliseconds) => AssertComesBack([Point(milliseconds, 33.513807, 36.276528)]);

    /// <summary>Two points of one millisecond, a clock that goes back, and points that belong to another hour in between.</summary>
    [Fact]
    public void The_order_is_the_one_of_the_numbers_and_not_of_the_moments()
    {
        AssertComesBack([Point(500, 33.5, 36.3), Point(500, 33.6, 36.3), Point(100, 33.7, 36.3), Point(3_599_999, 33.8, 36.3), Point(0, 33.9, 36.3)]);
        AssertComesBack([Point(0, 33.5, 36.3, number: 7), Point(1, 33.5, 36.3, number: 8), Point(2, 33.5, 36.3, number: 9_000), Point(3, 33.5, 36.3, PointVerdict.Mock, true, 9_002), Point(4, 33.5, 36.3, PointVerdict.Mock, true, 9_003)]);
        Assert.Throws<ArgumentException>(() => TrackForm.Write(Hour, [Point(0, 33.5, 36.3, number: 3), Point(1, 33.5, 36.3, number: 2)]));
    }

    /// <summary>A point in every second, of a drive at 50 km/h whose places jump by some metres.</summary>
    [Fact]
    public void An_hour_of_3600_points_comes_back_and_a_point_needs_few_bytes()
    {
        var random = new Random(21);
        TrackPoint[] Drive(int secondsApart) =>
        [
            .. Enumerable.Range(0, 3600 / secondsApart).Select(number => Point(
                (number * secondsApart * 1000) + random.Next(0, 400),
                33.5 + (number * secondsApart * 0.0001) + (random.NextDouble() * 0.0001),
                36.3 + (Math.Sin(number * secondsApart / 200.0) * 0.01) + (random.NextDouble() * 0.0001),
                random.Next(100) == 0 ? PointVerdict.Accuracy : PointVerdict.Accepted)),
        ];

        foreach (var secondsApart in (int[])[1, 5, 15])
        {
            var points = Drive(secondsApart);
            var bytes = AssertComesBack(points);
            var each = (double)bytes / points.Length;
            TestContext.Current.TestOutputHelper?.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{secondsApart} s apart: {each:F2} bytes a point"));
            Assert.InRange(each, 3, 12);
        }
    }

    [Fact]
    public void Bytes_that_are_no_track_are_refused_without_a_word_of_what_they_hold()
    {
        var bytes = TrackForm.Write(Hour, [Point(0, 33.513807, 36.276528, number: 0), Point(5000, 33.513907, 36.276628, number: 1)]);
        byte[][] wrong = [[], [2, .. bytes[1..]], bytes[..^1], [1], [1, 0, .. Enumerable.Repeat((byte)255, 12)]];

        foreach (var form in wrong)
        {
            var failure = Assert.Throws<InvalidDataException>(() => TrackForm.Read(Hour, form));
            Assert.DoesNotContain(failure.Message, char.IsDigit);
        }
    }

    /// <summary>A row for each hour of the moment that counts and each month of the measured time.</summary>
    [Fact]
    public void The_points_of_a_driver_stand_in_the_row_of_their_hour_and_month()
    {
        var midnight = new DateTimeOffset(2027, 2, 1, 0, 0, 0, TimeSpan.Zero);
        LocationPing[] pings =
        [
            Ping(midnight.AddMinutes(-70)), Ping(midnight.AddMinutes(-50)),
            // It was measured before the one after it, and counts later.
            Ping(midnight.AddMilliseconds(-2), countsAt: midnight.AddMinutes(5)), Ping(midnight.AddMilliseconds(-1)),
            Ping(midnight), Ping(midnight.AddMinutes(59)),
        ];

        var tracks = LocationTrack.Of(4, pings);

        Assert.Equal(
            ["2027-01-31 22 01 1", "2027-01-31 23 01 2", "2027-02-01 00 01 1", "2027-02-01 00 02 2"],
            tracks.Select(track => string.Create(CultureInfo.InvariantCulture, $"{track.Hour:yyyy-MM-dd HH} {track.Month:MM} {track.PointCount}")).Order(StringComparer.Ordinal));
        Assert.All(tracks, track => Assert.Equal((Driver, 4), (track.DriverId, track.Part)));
        Assert.True(LocationTrack.AreSame(pings, tracks));
        Assert.True(LocationTrack.AreSame(pings, [.. tracks.Reverse()]));
    }

    /// <summary>AC-21-p: nothing that a track can lose or change passes the comparison.</summary>
    [Fact]
    public void The_comparison_finds_every_difference()
    {
        LocationPing[] pings = [.. Enumerable.Range(0, 900).Select(number => Ping(Hour.AddSeconds(number * 5)))];
        var tracks = LocationTrack.Of(0, pings);
        Assert.Equal(2, tracks.Count);
        Assert.True(LocationTrack.AreSame(pings, tracks));

        // A point that the tracks do not have, and one too many.
        Assert.False(LocationTrack.AreSame([.. pings, Ping(Hour.AddMinutes(76))], tracks));
        Assert.False(LocationTrack.AreSame(pings[1..], tracks));
        Assert.False(LocationTrack.AreSame(pings, [tracks[0]]));
        Assert.False(LocationTrack.AreSame(pings, []));
        Assert.False(LocationTrack.AreSame(pings, [.. tracks, .. LocationTrack.Of(0, [Ping(Hour.AddDays(3))])]));
        Assert.False(LocationTrack.AreSame(pings, [.. tracks, .. LocationTrack.Of(0, [Ping(Hour.AddDays(60))])]));

        // Each thing that a track keeps of a point.
        var at = pings[450].MeasuredAt;
        Assert.False(IsSameWith(Ping(at, countsAt: at.AddMilliseconds(1))));
        Assert.False(IsSameWith(Ping(at, lat: 33.500001)));
        Assert.False(IsSameWith(Ping(at, lng: 36.300001)));
        Assert.False(IsSameWith(Ping(at, verdict: PointVerdict.Speed)));
        Assert.False(IsSameWith(Ping(at, isMock: true)));
        // And what it does not keep.
        Assert.True(IsSameWith(Ping(at.AddTicks(10), countsAt: at.AddTicks(9_999), accuracy: 49)));
        // Two points that changed their places in the order.
        Assert.False(LocationTrack.AreSame(pings, LocationTrack.Of(0, [.. pings[..10], Ping(pings[10].MeasuredAt, countsAt: pings[11].CountsAt), Ping(pings[11].MeasuredAt, countsAt: pings[10].CountsAt), .. pings[12..]])));

        // A row that holds the points of another hour, says another number, or cannot be read.
        Assert.False(IsSameWithFirst(track => Copy(track, hour: track.Hour.AddHours(-1))));
        Assert.False(IsSameWithFirst(track => Copy(track, count: track.PointCount - 1)));
        Assert.False(IsSameWithFirst(track => Copy(track, points: track.Points[..^2])));

        bool IsSameWith(LocationPing other) => LocationTrack.AreSame(pings, LocationTrack.Of(0, [.. pings[..450], other, .. pings[451..]]));

        bool IsSameWithFirst(Func<LocationTrack, LocationTrack> change) => LocationTrack.AreSame(pings, [change(tracks[0]), tracks[1]]);
    }

    private static LocationTrack Copy(LocationTrack track, DateTimeOffset? hour = null, int? count = null, byte[]? points = null) => new()
    {
        DriverId = track.DriverId,
        Hour = hour ?? track.Hour,
        Month = track.Month,
        Part = track.Part,
        PointCount = count ?? track.PointCount,
        Points = points ?? track.Points,
    };

    private static int AssertComesBack(IReadOnlyList<TrackPoint> points)
    {
        if (points.All(point => point.Ordinal < 0))
        {
            points = [.. points.Select((point, number) => Numbered(point, number))];
        }

        var bytes = TrackForm.Write(Hour, points);
        Assert.Equal(points.Select(Write), TrackForm.Read(Hour, bytes).Select(Write));
        return bytes.Length;

        static string Write(TrackPoint point) => string.Create(
            CultureInfo.InvariantCulture, $"{point.Ordinal} {point.CountsAt:HH:mm:ss.fff} {point.Lat} {point.Lng} {point.Place.Lat} {point.Verdict} {point.IsMock}");

        static TrackPoint Numbered(TrackPoint point, int number) => new()
        {
            Ordinal = number,
            CountsAt = point.CountsAt,
            Lat = point.Lat,
            Lng = point.Lng,
            Verdict = point.Verdict,
            IsMock = point.IsMock,
        };
    }

    /// <param name="number">Left out, the point gets the next number.</param>
    private static TrackPoint Point(
        int milliseconds, double lat, double lng, PointVerdict verdict = PointVerdict.Accepted, bool isMock = false, int number = -1) =>
        TrackPoint.Of(Ping(Hour.AddMilliseconds(milliseconds), lat, lng, verdict, isMock), number);

    private static LocationPing Ping(
        DateTimeOffset measuredAt, double lat = 33.5, double lng = 36.3, PointVerdict verdict = PointVerdict.Accepted, bool isMock = false,
        DateTimeOffset? countsAt = null, int accuracy = 6) => new()
        {
            DriverId = Driver,
            MeasuredAt = measuredAt,
            Place = new GeoPoint(lat, lng),
            AccuracyMetres = accuracy,
            IsMock = isMock,
            SentAt = measuredAt,
            ReceivedAt = measuredAt,
            CountsAt = countsAt ?? measuredAt,
            Verdict = verdict,
        };
}
