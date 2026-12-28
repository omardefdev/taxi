using Taxi.Modules.Tracking.Domain;
using Taxi.Shared.Settings;

namespace Taxi.Modules.Tracking.Application;

/// <summary>The way of a batch (F-07 section 5): the moment that counts, the checks, the write, and what the stored points move.</summary>
internal sealed class LocationIngest(LocationWriter writer, INewestPoints newest, RiderNews riders, ISettings settings, TimeProvider clock)
    : ILocationIngest
{
    public async Task<LocationsReceived> ReceiveAsync(Guid driverId, DateTimeOffset sentAt, IReadOnlyCollection<MeasuredPoint> points)
    {
        var now = clock.GetUtcNow();
        // In the order of their times. Of two points with one time the first one of the batch counts.
        var pings = points.Select(point => PingOf(point, driverId, sentAt, now)).OrderBy(ping => ping.MeasuredAt)
            .DistinctBy(ping => ping.MeasuredAt).ToList();
        var before = await newest.FindAsync([driverId]);
        (await RulesAsync()).Judge(pings, before?.GetValueOrDefault(driverId));

        var added = await writer.WriteAsync(pings);
        await UseAsync(driverId, added);
        return new(
            added.Count,
            points.Count - added.Count,
            added.Count(ping => ping.Verdict != PointVerdict.Accepted),
            PhoneClock.AheadSeconds(sentAt, now));
    }

    /// <summary>
    /// The points are stored, so nothing here fails the batch. Only what the table did not know and the checks accepted
    /// moves something.
    /// </summary>
    private async Task UseAsync(Guid driverId, IReadOnlyList<LocationPing> added)
    {
        if (added.Where(ping => ping.Verdict == PointVerdict.Accepted)
                .OrderBy(ping => ping.CountsAt).ThenBy(ping => ping.MeasuredAt).LastOrDefault() is { } last)
        {
            var point = NewestPoint.Of(last);
            await riders.TellAsync(driverId, point, await newest.PutAsync(driverId, point));
        }
    }

    private async Task<PointRules> RulesAsync() => new(
        await settings.GetAsync(TrackingSettings.BlocksMocks, CancellationToken.None),
        await settings.GetAsync(TrackingSettings.MostAccuracyMetres, CancellationToken.None),
        await settings.GetAsync(TrackingSettings.MostSpeedKmh, CancellationToken.None));

    private static LocationPing PingOf(MeasuredPoint point, Guid driver, DateTimeOffset sentAt, DateTimeOffset now) => new()
    {
        DriverId = driver,
        MeasuredAt = InMicroseconds(point.MeasuredAt),
        Place = point.Place,
        AccuracyMetres = point.AccuracyMetres,
        SpeedMetresPerSecond = point.SpeedMetresPerSecond,
        DirectionDegrees = point.DirectionDegrees,
        IsMock = point.IsMock,
        SentAt = sentAt,
        ReceivedAt = now,
        CountsAt = InMicroseconds(PhoneClock.MomentOf(point.MeasuredAt, sentAt, now)),
    };

    /// <summary>The database keeps no smaller part of a second. The time is half of the key of a point, and the store has the same moment as the table.</summary>
    private static DateTimeOffset InMicroseconds(DateTimeOffset time) =>
        new(time.UtcTicks - (time.UtcTicks % TimeSpan.TicksPerMicrosecond), TimeSpan.Zero);
}
