using System.Globalization;

namespace Taxi.Shared.Primitives;

/// <summary>
/// The time of the clocks in Damascus (docs/spec/02-conventions.md section 4). A moment is stored and sent in
/// UTC, and only this type turns it into a day and a time of the day, or back.
/// </summary>
public static class DamascusTime
{
    /// <summary>
    /// Syria has no summer time since October 2022. The number stands here and does not come from the time zones
    /// of the computer, because old data still move the clock in summer, and a price would start an hour off.
    /// </summary>
    private static readonly TimeSpan AheadOfUtc = TimeSpan.FromHours(3);

    /// <summary>The moment in UTC at which the clocks of Damascus show a day and a time.</summary>
    public static DateTimeOffset MomentOf(DateOnly day, TimeOnly time) => new DateTimeOffset(day.ToDateTime(time), AheadOfUtc).ToUniversalTime();

    /// <summary>What the clocks of Damascus show at a moment.</summary>
    public static (DateOnly Day, TimeOnly Time) Of(DateTimeOffset moment)
    {
        var clock = moment.ToOffset(AheadOfUtc).DateTime;
        return (DateOnly.FromDateTime(clock), TimeOnly.FromDateTime(clock));
    }

    /// <summary>A moment for a page, to the minute: <c>2027-03-01 00:00</c>. It is the same in every language.</summary>
    public static string Write(DateTimeOffset moment)
    {
        var (day, time) = Of(moment);
        return $"{Write(day)} {Write(time)}";
    }

    /// <summary>A day as a page shows it and a form takes it: <c>2027-03-01</c>.</summary>
    public static string Write(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>A time of the day as a page shows it and a form takes it: <c>00:00</c>.</summary>
    public static string Write(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);
}
