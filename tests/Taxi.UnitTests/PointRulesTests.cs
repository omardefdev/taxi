using Taxi.Modules.Tracking.Domain;
using Taxi.Shared.Primitives;

namespace Taxi.UnitTests;

/// <summary>The verdicts of the points at the edges of their limits (AC-17-i, F-07/AC-3, C-11/AC-8).</summary>
public class PointRulesTests
{
    /// <summary>One degree of latitude.</summary>
    private const double MetresOfADegree = 111_195.08;

    private static readonly DateTimeOffset Now = new(2027, 1, 12, 9, 30, 0, TimeSpan.Zero);

    private static readonly GeoPoint Damascus = new(33.5138, 36.2765);

    private static readonly PointRules Rules = new(blocksMocks: true, mostAccuracyMetres: 50, mostSpeedKmh: 160);

    [Theory]
    [InlineData(0, nameof(PointVerdict.Accepted))]
    [InlineData(50, nameof(PointVerdict.Accepted))]
    [InlineData(51, nameof(PointVerdict.Accuracy))]
    [InlineData(80, nameof(PointVerdict.Accuracy))]
    [InlineData(null, nameof(PointVerdict.Accuracy))]
    public void A_point_needs_an_accuracy_within_the_limit(int? accuracy, string verdict)
    {
        Assert.Equal(verdict, Judge(Point(0, 0, accuracy)).ToString());
    }

    [Fact]
    public void A_mock_location_counts_only_while_the_switch_is_off()
    {
        var allowing = new PointRules(blocksMocks: false, mostAccuracyMetres: 50, mostSpeedKmh: 160);

        Assert.Equal(PointVerdict.Mock, Judge(Point(0, 0, isMock: true)));
        Assert.Equal([PointVerdict.Accepted, PointVerdict.Accuracy, PointVerdict.Speed], Judge(
            allowing, null, Point(-9, 0, isMock: true), Point(-8, 0, 51, isMock: true), Point(-7, 5000, isMock: true)));
    }

    [Theory]
    // 160 km/h are 44.44 metres in a second, and each point takes the metres of its accuracy away.
    [InlineData(10, 444, 0, 0, nameof(PointVerdict.Accepted))]
    [InlineData(10, 445, 0, 0, nameof(PointVerdict.Speed))]
    [InlineData(10, 474, 10, 20, nameof(PointVerdict.Accepted))]
    [InlineData(10, 475, 10, 20, nameof(PointVerdict.Speed))]
    // Nearer than one second counts as one second.
    [InlineData(0.2, 44, 0, 0, nameof(PointVerdict.Accepted))]
    [InlineData(0.2, 45, 0, 0, nameof(PointVerdict.Speed))]
    // A jump of 5 km within 10 seconds.
    [InlineData(10, 5000, 50, 50, nameof(PointVerdict.Speed))]
    // A point before that is older than 20 seconds says nothing.
    [InlineData(20, 5000, 50, 50, nameof(PointVerdict.Speed))]
    [InlineData(21, 5000, 50, 50, nameof(PointVerdict.Accepted))]
    public void A_point_is_refused_when_it_needs_too_much_speed(double seconds, int metres, int accuracyBefore, int accuracy, string verdict)
    {
        var (before, point) = (Point(-seconds, 0, accuracyBefore), Point(0, metres, accuracy));

        // The point before is in the same batch, or it is the newest one from before the batch.
        Assert.Equal([PointVerdict.Accepted, Enum.Parse<PointVerdict>(verdict)], Judge(Rules, null, before, point));
        Assert.Equal([Enum.Parse<PointVerdict>(verdict)], Judge(Rules, NewestPoint.Of(before), Point(0, metres, accuracy)));
    }

    [Fact]
    public void Without_a_point_before_the_speed_passes()
    {
        Assert.Equal(PointVerdict.Accepted, Judge(Point(0, 50_000)));
        // A newest point that was measured later, or at the same time, is none before.
        Assert.Equal([PointVerdict.Accepted], Judge(Rules, NewestPoint.Of(Point(5, 0)), Point(0, 5000)));
        Assert.Equal([PointVerdict.Accepted], Judge(Rules, NewestPoint.Of(Point(0, 0)), Point(0, 5000)));
    }

    [Fact]
    public void Only_an_accepted_point_is_a_point_before()
    {
        // The jump is refused, and the way goes on from where the driver was.
        Assert.Equal(
            [PointVerdict.Accepted, PointVerdict.Speed, PointVerdict.Accepted, PointVerdict.Accuracy, PointVerdict.Accepted],
            Judge(Rules, null, Point(-20, 0), Point(-15, 5000), Point(-10, 100), Point(-5, 4000, 90), Point(0, 200)));
    }

    [Fact]
    public void The_point_before_is_the_last_one_of_the_batch_and_of_what_was_known()
    {
        var known = NewestPoint.Of(Point(-6, 5000));

        // The first point is older than the known one. The second one stands near the known one, and not near the first.
        Assert.Equal([PointVerdict.Accepted, PointVerdict.Accepted], Judge(Rules, known, Point(-30, 0), Point(0, 5010)));
        Assert.Equal([PointVerdict.Accepted, PointVerdict.Speed], Judge(Rules, known, Point(-10, 0), Point(0, 10)));
    }

    [Fact]
    public void The_first_check_that_fails_names_the_verdict()
    {
        var before = NewestPoint.Of(Point(-5, 0));

        Assert.Equal([PointVerdict.Clock], Judge(Rules, before, Point(31, 5000, 90, isMock: true)));
        Assert.Equal([PointVerdict.Mock], Judge(Rules, before, Point(0, 5000, 90, isMock: true)));
        Assert.Equal([PointVerdict.Accuracy], Judge(Rules, before, Point(0, 5000, 90)));
        Assert.Equal([PointVerdict.Speed], Judge(Rules, before, Point(0, 5000)));
        Assert.Equal([PointVerdict.Accepted], Judge(Rules, before, Point(30, 5)));
    }

    private static PointVerdict Judge(LocationPing ping) => Assert.Single(Judge(Rules, null, ping));

    private static PointVerdict[] Judge(PointRules rules, NewestPoint? newest, params LocationPing[] pings)
    {
        rules.Judge(pings, newest);
        return [.. pings.Select(ping => ping.Verdict)];
    }

    /// <param name="seconds">When it was measured, from the moment of its arrival on.</param>
    /// <param name="metres">So far north of the first place.</param>
    /// <param name="accuracy">Its accuracy in metres.</param>
    /// <param name="isMock">Whether the phone calls it a mock location.</param>
    private static LocationPing Point(double seconds, double metres, int? accuracy = 5, bool isMock = false) => new()
    {
        DriverId = Guid.Empty,
        MeasuredAt = Now.AddSeconds(seconds),
        Place = new(Damascus.Lat + (metres / MetresOfADegree), Damascus.Lng),
        AccuracyMetres = accuracy,
        IsMock = isMock,
        SentAt = Now,
        ReceivedAt = Now,
        CountsAt = Now,
    };
}
