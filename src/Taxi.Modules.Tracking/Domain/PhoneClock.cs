namespace Taxi.Modules.Tracking.Domain;

/// <summary>
/// The clock of a phone, which can be wrong. A point brings two times from its phone, the one of its measurement
/// and the one of its sending, and nothing promises that both come from the same clock.
/// </summary>
internal static class PhoneClock
{
    /// <summary>So far a clock may be away before somebody is told of it.</summary>
    private const int ToleratedSeconds = 30;

    /// <summary>
    /// The moment that counts of a point: the later one of its two readings, and never later than its arrival. The
    /// time of the measurement is right as it stands when the satellites stamped the point. When the clock of the
    /// phone did, it is right after it moved by the difference between the arrival and the sending.
    /// </summary>
    public static DateTimeOffset MomentOf(DateTimeOffset measuredAt, DateTimeOffset sentAt, DateTimeOffset receivedAt)
    {
        // With ticks, because a phone can name a year that no date can move away from.
        var moved = measuredAt.UtcTicks + (receivedAt.UtcTicks - sentAt.UtcTicks);
        return new(Math.Min(receivedAt.UtcTicks, Math.Max(measuredAt.UtcTicks, moved)), TimeSpan.Zero);
    }

    /// <summary>Whether a point names a time that no clock can explain: it is too much later than both other times.</summary>
    public static bool IsImpossible(DateTimeOffset measuredAt, DateTimeOffset sentAt, DateTimeOffset receivedAt) =>
        measuredAt - (sentAt > receivedAt ? sentAt : receivedAt) > TimeSpan.FromSeconds(ToleratedSeconds);

    /// <summary>
    /// By how many whole seconds the clock of the phone is ahead, or behind when the number is negative. Null while it
    /// is no more than 30, which a slow network can make too.
    /// </summary>
    public static long? AheadSeconds(DateTimeOffset sentAt, DateTimeOffset receivedAt)
    {
        var seconds = (sentAt - receivedAt).Ticks / TimeSpan.TicksPerSecond;
        return Math.Abs(seconds) > ToleratedSeconds ? seconds : null;
    }
}
