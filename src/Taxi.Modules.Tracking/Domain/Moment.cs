namespace Taxi.Modules.Tracking.Domain;

/// <summary>
/// A time as a number that grows with it: microseconds since 1970. The fast store and an app keep it without a loss for
/// the next two hundred years, although both count with fractions.
/// </summary>
internal static class Moment
{
    public static long Of(DateTimeOffset time) => (time - DateTimeOffset.UnixEpoch).Ticks / TimeSpan.TicksPerMicrosecond;

    public static DateTimeOffset At(long moment) => DateTimeOffset.UnixEpoch.AddTicks(moment * TimeSpan.TicksPerMicrosecond);

    /// <summary>A time without the parts of a millisecond. A track keeps no smaller part, so a trace has none either.</summary>
    public static DateTimeOffset InMilliseconds(DateTimeOffset time) => new(time.UtcTicks - (time.UtcTicks % TimeSpan.TicksPerMillisecond), TimeSpan.Zero);

    /// <summary>The first time whose millisecond is after the one of this time.</summary>
    public static DateTimeOffset NextMillisecond(DateTimeOffset time) => InMilliseconds(time).AddMilliseconds(1);
}
