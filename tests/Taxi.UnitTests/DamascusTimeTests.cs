using System.Globalization;
using Taxi.Shared.Primitives;

namespace Taxi.UnitTests;

/// <summary>The time of Damascus, PLAN-15 section 3.13. The pipeline runs it under both cultures.</summary>
public class DamascusTimeTests
{
    [Theory]
    [InlineData("2027-01-15", "00:00", "2027-01-14T21:00:00Z")]
    [InlineData("2027-01-15", "14:30", "2027-01-15T11:30:00Z")]
    [InlineData("2027-07-15", "00:00", "2027-07-14T21:00:00Z")]
    [InlineData("2027-07-15", "14:30", "2027-07-15T11:30:00Z")]
    [InlineData("2027-12-31", "23:59", "2027-12-31T20:59:00Z")]
    [InlineData("2028-02-29", "02:59", "2028-02-28T23:59:00Z")]
    public void A_day_and_a_time_lie_three_hours_ahead_of_utc_in_winter_and_in_summer(string day, string time, string utc)
    {
        var moment = DateTimeOffset.Parse(utc, CultureInfo.InvariantCulture);
        var (wantedDay, wantedTime) = (DateOnly.Parse(day, CultureInfo.InvariantCulture), TimeOnly.Parse(time, CultureInfo.InvariantCulture));

        Assert.Equal(moment, DamascusTime.MomentOf(wantedDay, wantedTime));
        Assert.Equal(TimeSpan.Zero, DamascusTime.MomentOf(wantedDay, wantedTime).Offset);
        Assert.Equal((wantedDay, wantedTime), DamascusTime.Of(moment));
        Assert.Equal((wantedDay, wantedTime), DamascusTime.Of(moment.ToOffset(TimeSpan.FromHours(-8))));
        Assert.Equal($"{day} {time}", DamascusTime.Write(moment));
    }

    [Fact]
    public void The_seconds_of_a_moment_do_not_show_and_the_next_day_begins_at_midnight()
    {
        var last = DamascusTime.MomentOf(new(2027, 3, 1), new(23, 59));

        Assert.Equal("2027-03-01 23:59", DamascusTime.Write(last.AddSeconds(59)));
        Assert.Equal("2027-03-02 00:00", DamascusTime.Write(last.AddMinutes(1)));
    }
}
