namespace Taxi.Modules.Tracking.Domain;

/// <summary>
/// A time as a number that grows with it: microseconds since 1970. The fast store and an app keep it without a loss for
/// the next two hundred years, although both count with fractions.
/// </summary>
internal static class Moment
{
    public static long Of(DateTimeOffset time) => (time - DateTimeOffset.UnixEpoch).Ticks / TimeSpan.TicksPerMicrosecond;

    public static DateTimeOffset At(long moment) => DateTimeOffset.UnixEpoch.AddTicks(moment * TimeSpan.TicksPerMicrosecond);
}
