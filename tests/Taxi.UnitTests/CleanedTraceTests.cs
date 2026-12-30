using Taxi.Modules.Tracking.Domain;
using Taxi.Shared.Primitives;

namespace Taxi.UnitTests;

/// <summary>AC-21-f and C-15/AC-6: the cleaning of a trace, with places that the test chooses and a noise from a fixed seed.</summary>
public class CleanedTraceTests
{
    /// <summary>One degree of latitude.</summary>
    private const double MetresOfADegree = 111_195.08;

    private const int MostSpeedKmh = 160;

    private static readonly DateTimeOffset Start = new(2027, 1, 12, 9, 30, 0, TimeSpan.Zero);

    /// <summary>10 km at 40 km/h, with a place every five seconds.</summary>
    private static readonly TracePoint[] TenKilometres = [.. Enumerable.Range(0, 181).Select(index => Point(5 * index, 55.556 * index))];

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(90, 0)]
    [InlineData(179, 0)]
    [InlineData(180, 0)]
    [InlineData(1, 120)]
    [InlineData(90, 120)]
    [InlineData(180, 120)]
    [InlineData(90, 900)]
    public void One_false_place_30_kilometres_away_changes_a_way_of_10_kilometres_by_less_than_2_percent(int where, int pauseBefore)
    {
        var trace = TenKilometres.Select((point, index) => index == where
            ? Point(SecondOf(index), 55.556 * index, east: 30_000)
            : Point(SecondOf(index), 55.556 * index)).ToList();
        if (pauseBefore > 0)
        {
            // After a pause the false place passes the check of its arrival, and that check refuses the true ones for 20 seconds.
            trace.RemoveRange(where + 1, Math.Min(3, trace.Count - where - 1));
        }

        var cleaned = CleanedTrace.Of(trace, MostSpeedKmh);

        Assert.InRange(LengthOf(cleaned), 9_800, 10_200);
        Assert.DoesNotContain(cleaned.Points, point => point.Place.Lng > 36.5);

        int SecondOf(int index) => (5 * index) + (index >= where ? pauseBefore : 0);
    }

    [Fact]
    public void Two_false_places_side_by_side_and_one_in_every_forty_go_too()
    {
        TracePoint[] pair = [.. TenKilometres.Select((point, index) => index is 60 or 61 ? Point(5 * index, 55.556 * index, east: 30_000) : point)];
        TracePoint[] many = [.. TenKilometres.Select((point, index) => index % 40 == 0 ? Point(5 * index, 55.556 * index, east: 30_000) : point)];

        Assert.InRange(LengthOf(CleanedTrace.Of(pair, MostSpeedKmh)), 9_800, 10_200);
        Assert.InRange(LengthOf(CleanedTrace.Of(many, MostSpeedKmh)), 9_800, 10_200);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(8)]
    [InlineData(20)]
    public void An_hour_on_one_spot_with_jumps_of_10_metres_adds_less_than_50(int accuracy)
    {
        var random = new Random(7);
        var trace = Enumerable.Range(0, 721).Select(index => Jumping(random, 5 * index, 0, 10, accuracy)).ToList();

        var cleaned = CleanedTrace.Of(trace, MostSpeedKmh);

        Assert.InRange(LengthOf(cleaned), 0, 49);
        Assert.Empty(cleaned.Gaps);
    }

    [Theory]
    [InlineData(0, 8)]
    [InlineData(5, 5)]
    [InlineData(10, 8)]
    [InlineData(10, 20)]
    public void Two_kilometres_at_10_kmh_are_measured_within_5_percent(int jump, int accuracy)
    {
        var random = new Random(7);
        var trace = Enumerable.Range(0, 145).Select(index => Jumping(random, 5 * index, 2_000.0 * index / 144, jump, accuracy)).ToList();

        Assert.InRange(LengthOf(CleanedTrace.Of(trace, MostSpeedKmh)), 1_900, 2_100);
    }

    [Theory]
    // 20 metres, or the accuracy of the last step when that is worse.
    [InlineData(19.8, 6, 1)]
    [InlineData(20.3, 6, 2)]
    [InlineData(34.8, 35, 1)]
    [InlineData(35.3, 35, 2)]
    public void A_step_is_longer_than_the_jumps_of_a_vehicle_that_stands(double metres, int accuracy, int steps)
    {
        Assert.Equal(steps, CleanedTrace.Of([Point(0, 0, accuracy: accuracy), Point(5, metres)], MostSpeedKmh).Points.Count);
    }

    [Fact]
    public void Two_steps_never_have_the_same_second()
    {
        TracePoint[] trace = [Point(0.1, 0), Point(0.9, 30), Point(1, 40), Point(1.9, 70), Point(2, 71)];

        Assert.Equal([0.1, 1, 2], SecondsOf(CleanedTrace.Of(trace, MostSpeedKmh)));
    }

    [Fact]
    public void A_gap_is_more_than_60_seconds_between_two_neighbours_of_the_trace()
    {
        TracePoint[] trace = [Point(0, 0), Point(5, 50), Point(65, 500), Point(126, 1_000), Point(131, 1_050)];

        var cleaned = CleanedTrace.Of(trace, MostSpeedKmh);

        Assert.Equal((5, 3), (cleaned.Points.Count, Assert.Single(cleaned.Gaps)));
    }

    [Fact]
    public void A_vehicle_that_stands_is_no_gap_and_a_pause_after_it_begins_where_it_stood()
    {
        // It stands for five minutes, and goes on.
        TracePoint[] standing = [Point(0, 0), .. Enumerable.Range(1, 60).Select(index => Point(5 * index, 40 + (index % 2))), Point(305, 100)];
        Assert.Equal((3, 0), (CleanedTrace.Of(standing, MostSpeedKmh).Points.Count, CleanedTrace.Of(standing, MostSpeedKmh).Gaps.Count));

        // It stands, is silent for five minutes, and is somewhere else.
        TracePoint[] silent = [.. standing[..^1], Point(600, 3_000), Point(605, 3_050)];
        var cleaned = CleanedTrace.Of(silent, MostSpeedKmh);
        Assert.Equal([0, 5, 600, 605], SecondsOf(cleaned));
        Assert.Equal(2, Assert.Single(cleaned.Gaps));

        // It is silent, and is still there.
        Assert.Empty(CleanedTrace.Of([.. standing[..^1], Point(600, 41), Point(605, 100)], MostSpeedKmh).Gaps);
    }

    [Fact]
    public void Nothing_and_one_point_are_what_they_are()
    {
        Assert.Empty(CleanedTrace.Of([], MostSpeedKmh).Points);
        Assert.Single(CleanedTrace.Of([Point(0, 0)], MostSpeedKmh).Points);
        // Many places at one moment: no vehicle was at more than one of them.
        Assert.Single(CleanedTrace.Of([.. Enumerable.Range(0, 50).Select(index => Point(0, 1_000 * index))], MostSpeedKmh).Points);
    }

    [Fact]
    public void The_limit_of_the_speed_is_the_one_of_the_setting()
    {
        // 500 metres in 10 seconds are 180 km/h. Each accuracy takes 6 metres away.
        TracePoint[] trace = [Point(0, 0), Point(5, 40), Point(15, 540)];

        Assert.Equal(2, CleanedTrace.Of(trace, 160).Points.Count);
        Assert.Equal(3, CleanedTrace.Of(trace, 200).Points.Count);
    }

    /// <summary>The way of a day, whose second half is unreachable from the first one for a long time.</summary>
    [Fact]
    public void A_long_trace_with_a_jump_is_cleaned_at_once()
    {
        TracePoint[] trace = [.. Enumerable.Range(0, 17_280).Select(index => Point(5 * index, 30 * (index % 500), east: index < 8_640 ? 0 : 300_000))];

        var watch = System.Diagnostics.Stopwatch.StartNew();
        var cleaned = CleanedTrace.Of(trace, MostSpeedKmh);

        Assert.InRange(watch.Elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(3));
        Assert.InRange(cleaned.Points.Count, 8_000, 17_280);
    }

    private static double LengthOf(CleanedTrace trace) =>
        trace.Points.Zip(trace.Points.Skip(1), (one, next) => one.Place.MetresTo(next.Place)).Sum();

    private static IEnumerable<double> SecondsOf(CleanedTrace trace) =>
        trace.Points.Select(point => Math.Round((point.MeasuredAt - Start).TotalSeconds, 3));

    /// <summary>A place up to some metres away from the true one, at any side of it.</summary>
    private static TracePoint Jumping(Random random, double second, double north, double most, int accuracy)
    {
        var (far, turn) = (most * Math.Sqrt(random.NextDouble()), random.NextDouble() * 2 * Math.PI);
        return Point(second, north + (far * Math.Cos(turn)), far * Math.Sin(turn), accuracy);
    }

    private static TracePoint Point(double second, double north, double east = 0, int accuracy = 6) => new()
    {
        Place = new(33.5 + (north / MetresOfADegree), 36.3 + (east / (MetresOfADegree * Math.Cos(double.DegreesToRadians(33.5))))),
        CountsAt = Start.AddSeconds(second),
        MeasuredAt = Start.AddSeconds(second),
        AccuracyMetres = accuracy,
    };
}
