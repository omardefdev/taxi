using Taxi.Modules.Tracking.Domain;

namespace Taxi.UnitTests;

/// <summary>The moment that counts, for phones with a right and with a wrong clock (AC-17-h).</summary>
public class PhoneClockTests
{
    private static readonly DateTimeOffset Arrival = new(2027, 1, 12, 9, 30, 0, TimeSpan.Zero);

    /// <param name="ahead">So many seconds the clock of the phone is ahead.</param>
    /// <param name="kept">So many seconds the phone kept the point.</param>
    /// <param name="satellites">Whether the satellites stamped the point, or the clock of the phone.</param>
    /// <param name="counts">So many seconds before its arrival the point counts.</param>
    [Theory]
    [InlineData(0, 0, true, 0)]
    [InlineData(0, 0, false, 0)]
    [InlineData(0, 60, true, 60)]
    [InlineData(0, 60, false, 60)]
    [InlineData(120, 0, true, 0)]
    [InlineData(120, 0, false, 0)]
    [InlineData(120, 60, true, 60)]
    // The two readings are one minute apart, and the arrival bounds the later one.
    [InlineData(120, 60, false, 0)]
    [InlineData(120, 180, false, 60)]
    [InlineData(-120, 0, true, 0)]
    [InlineData(-120, 0, false, 0)]
    [InlineData(-120, 60, true, 0)]
    [InlineData(-120, 180, true, 60)]
    [InlineData(-120, 60, false, 60)]
    [InlineData(-25, 0, true, 0)]
    [InlineData(-25, 0, false, 0)]
    [InlineData(-25, 60, true, 35)]
    [InlineData(-25, 60, false, 60)]
    public void A_point_counts_from_the_later_one_of_its_two_readings(int ahead, int kept, bool satellites, int counts)
    {
        var sent = Arrival.AddSeconds(ahead);
        var measured = Arrival.AddSeconds((satellites ? 0 : ahead) - kept);

        var moment = PhoneClock.MomentOf(measured, sent, Arrival);

        Assert.Equal(Arrival.AddSeconds(-counts), moment);
        // It is never older than it is, and never newer by more than the phone kept it.
        Assert.InRange(moment, Arrival.AddSeconds(-kept), Arrival);
    }

    [Theory]
    [InlineData(10, 0)]
    [InlineData(10, 100_000)]
    [InlineData(100_000, -100_000)]
    public void No_moment_is_later_than_the_arrival(int measured, int sent)
    {
        Assert.Equal(Arrival, PhoneClock.MomentOf(Arrival.AddSeconds(measured), Arrival.AddSeconds(sent), Arrival));
    }

    [Fact]
    public void A_phone_may_name_any_year()
    {
        var (first, last) = (DateTimeOffset.MinValue, DateTimeOffset.MaxValue);

        Assert.Equal(Arrival, PhoneClock.MomentOf(last, first, Arrival));
        Assert.Equal(first, PhoneClock.MomentOf(first, last, Arrival));
        Assert.True(PhoneClock.IsImpossible(last, first, Arrival));
        Assert.False(PhoneClock.IsImpossible(first, last, Arrival));
        Assert.Equal((last - Arrival).Ticks / TimeSpan.TicksPerSecond, PhoneClock.AheadSeconds(last, Arrival));
    }

    [Theory]
    [InlineData(30, 0, false)]
    [InlineData(31, 0, true)]
    // The phone is ahead, and its own clock explains the time.
    [InlineData(150, 120, false)]
    [InlineData(151, 120, true)]
    // The phone is behind, and the arrival explains it.
    [InlineData(30, -120, false)]
    [InlineData(31, -120, true)]
    public void A_time_is_impossible_when_it_is_too_much_later_than_both_other_times(int measured, int sent, bool impossible)
    {
        Assert.Equal(impossible, PhoneClock.IsImpossible(Arrival.AddSeconds(measured), Arrival.AddSeconds(sent), Arrival));
    }

    [Theory]
    [InlineData(0, null)]
    [InlineData(30, null)]
    [InlineData(30.9, null)]
    [InlineData(31, 31L)]
    [InlineData(300.4, 300L)]
    [InlineData(-30, null)]
    [InlineData(-30.9, null)]
    [InlineData(-31, -31L)]
    public void The_answer_names_a_difference_of_more_than_30_seconds(double ahead, long? seconds)
    {
        Assert.Equal(seconds, PhoneClock.AheadSeconds(Arrival.AddSeconds(ahead), Arrival));
    }
}
