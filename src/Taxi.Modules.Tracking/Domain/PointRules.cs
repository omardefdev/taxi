namespace Taxi.Modules.Tracking.Domain;

/// <summary>The checks of a point (F-07 BR-2), with the limits that hold for one batch.</summary>
/// <param name="blocksMocks">Whether a mock location is refused.</param>
/// <param name="mostAccuracyMetres">The worst accuracy that passes.</param>
/// <param name="mostSpeedKmh">The highest speed between two points that passes.</param>
internal sealed class PointRules(bool blocksMocks, int mostAccuracyMetres, int mostSpeedKmh)
{
    private const double KmhPerMetreInASecond = 3.6;

    /// <summary>A point before says nothing of the next one after so long.</summary>
    private static readonly TimeSpan BeforeCountsFor = TimeSpan.FromSeconds(20);

    /// <summary>Two points at nearly the same time would need an endless speed for a step of one metre.</summary>
    private static readonly TimeSpan ShortestTime = TimeSpan.FromSeconds(1);

    /// <summary>Gives each point of a batch its verdict.</summary>
    /// <param name="pings">Points of one driver, in the order of their measured times.</param>
    /// <param name="newest">The newest accepted point of the driver from before the batch, or null.</param>
    public void Judge(IEnumerable<LocationPing> pings, NewestPoint? newest)
    {
        LocationPing? last = null;
        foreach (var ping in pings)
        {
            ping.Verdict = VerdictOf(ping, last, newest);
            if (ping.Verdict == PointVerdict.Accepted)
            {
                last = ping;
            }
        }
    }

    /// <summary>The first check that fails names the verdict.</summary>
    private PointVerdict VerdictOf(LocationPing ping, LocationPing? last, NewestPoint? newest) => ping switch
    {
        _ when PhoneClock.IsImpossible(ping.MeasuredAt, ping.SentAt, ping.ReceivedAt) => PointVerdict.Clock,
        { IsMock: true } when blocksMocks => PointVerdict.Mock,
        { AccuracyMetres: null } => PointVerdict.Accuracy,
        { AccuracyMetres: { } accuracy } when accuracy > mostAccuracyMetres => PointVerdict.Accuracy,
        { AccuracyMetres: { } accuracy } when IsTooFast(ping, accuracy, last, newest) => PointVerdict.Speed,
        _ => PointVerdict.Accepted,
    };

    private bool IsTooFast(LocationPing ping, int accuracy, LocationPing? last, NewestPoint? newest)
    {
        // The one that was measured last before the point. A late batch has points from before the newest one.
        var before = newest is not null && newest.MeasuredAt < ping.MeasuredAt && (last is null || newest.MeasuredAt > last.MeasuredAt)
            ? newest
            : last is null ? null : NewestPoint.Of(last);
        if (before is null || ping.MeasuredAt - before.MeasuredAt > BeforeCountsFor)
        {
            return false;
        }

        var time = ping.MeasuredAt - before.MeasuredAt;
        return before.Place.MetresTo(ping.Place) - before.AccuracyMetres - accuracy
            > mostSpeedKmh / KmhPerMetreInASecond * Math.Max(ShortestTime.TotalSeconds, time.TotalSeconds);
    }
}
