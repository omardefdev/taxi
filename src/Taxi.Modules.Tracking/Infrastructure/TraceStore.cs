using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Tracking.Application;
using Taxi.Modules.Tracking.Domain;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Tracking.Infrastructure;

/// <summary>Reads traces from the raw points and from the tracks.</summary>
internal sealed class TraceStore(TrackingDbContext context) : ITraceStore
{
    /// <summary>
    /// The tracks of a month count from the moment on at which its partition is gone. Until then every point of it is a raw
    /// one, in the table or among the partitions that have left it. All of this is one statement: before it looks, it holds
    /// each table that it names, so no partition goes while it reads, and it sees either the points of a partition or their
    /// tracks. The points that came from <c>location_pings_elsewhere</c> left it in the transaction that wrote their tracks.
    /// </summary>
    public async Task<IReadOnlyList<TracePoint>> ReadAsync(
        Guid driverId, DateTimeOffset after, DateTimeOffset until, CancellationToken cancellationToken)
    {
        var (from, to) = (Moment.NextMillisecond(after), Moment.NextMillisecond(until));
        var rows = await context.Database.SqlQuery<TraceRow>(
            $"""
            SELECT ping.measured_at, ping.counts_at, ST_Y(ping.place::geometry) AS lat, ST_X(ping.place::geometry) AS lng, ping.accuracy_metres,
                NULL::timestamptz AS hour, NULL::date AS month, 0 AS part, NULL::bytea AS points
            FROM (SELECT * FROM tracking.location_pings UNION ALL SELECT * FROM tracking.location_pings_leaving) AS ping
            WHERE ping.driver_id = {driverId} AND ping.verdict = 'Accepted' AND ping.counts_at >= {from} AND ping.counts_at < {to}
            UNION ALL
            SELECT NULL, NULL, NULL, NULL, NULL, track.hour, track.month, track.part, track.points
            FROM tracking.location_tracks AS track
            WHERE track.driver_id = {driverId} AND track.hour >= {TrackPoint.HourOf(from)} AND track.hour < {to}
                AND (track.part > 0 OR NOT EXISTS (
                    SELECT 1 FROM pg_class
                    WHERE relnamespace = 'tracking'::regnamespace AND relname = 'location_pings_' || to_char(track.month, 'YYYY_MM')))
            """).ToListAsync(cancellationToken);

        var raw = rows.Where(row => row.Points is null).OrderBy(row => row.MeasuredAt)
            .Select(row => (Month: PointMonth.Of(row.MeasuredAt!.Value).First, List: "raw", Point: OfRaw(row)));
        var kept = rows.Where(row => row.Points is not null)
            .SelectMany(row => TrackForm.Read(row.Hour!.Value, row.Points!).Select(point => (row.Month, row.Part, Point: point)))
            .Where(one => one.Point.Verdict == PointVerdict.Accepted && one.Point.CountsAt >= from && one.Point.CountsAt < to)
            .OrderBy(one => one.Point.Ordinal)
            .Select(one => (Month: one.Month!.Value, List: $"{one.Part}", Point: OfTrack(one.Point)));
        return
        [
            .. raw.Concat(kept).GroupBy(found => found.Month).OrderBy(month => month.Key)
                .SelectMany(month => Merge([.. month.GroupBy(found => found.List).Select(list => list.Select(found => found.Point).ToList())])),
        ];
    }

    /// <summary>
    /// The points of one month from several places. Each list has its order, and a track says no more of a measured time. So
    /// the moments that count decide which list goes on, and mostly there is one list alone. A phone that sends a point again
    /// after its month has left makes it a second time, and it is read once.
    /// </summary>
    private static List<TracePoint> Merge(List<List<TracePoint>> lists)
    {
        var merged = lists[0];
        foreach (var list in lists.Skip(1))
        {
            merged = Merge(merged, list);
        }

        return merged;
    }

    private static List<TracePoint> Merge(List<TracePoint> one, List<TracePoint> other)
    {
        var (merged, i, j) = (new List<TracePoint>(one.Count + other.Count), 0, 0);
        while (i < one.Count && j < other.Count)
        {
            if (one[i].CountsAt == other[j].CountsAt && one[i].Place == other[j].Place)
            {
                j++;
            }
            else
            {
                merged.Add(one[i].CountsAt <= other[j].CountsAt ? one[i++] : other[j++]);
            }
        }

        merged.AddRange(one[i..]);
        merged.AddRange(other[j..]);
        return merged;
    }

    private static TracePoint OfRaw(TraceRow row) => new()
    {
        Place = new GeoPoint(row.Lat!.Value, row.Lng!.Value),
        CountsAt = Moment.InMilliseconds(row.CountsAt!.Value),
        MeasuredAt = row.MeasuredAt!.Value,
        AccuracyMetres = row.AccuracyMetres ?? TracePoint.UnknownAccuracyMetres,
    };

    private static TracePoint OfTrack(TrackPoint point) => new()
    {
        Place = point.Place,
        CountsAt = point.CountsAt,
        MeasuredAt = point.CountsAt,
        AccuracyMetres = TracePoint.UnknownAccuracyMetres,
    };

    /// <summary>A raw point, or a track.</summary>
    private sealed class TraceRow
    {
        public DateTimeOffset? MeasuredAt { get; init; }

        public DateTimeOffset? CountsAt { get; init; }

        public double? Lat { get; init; }

        public double? Lng { get; init; }

        public int? AccuracyMetres { get; init; }

        public DateTimeOffset? Hour { get; init; }

        public DateOnly? Month { get; init; }

        public int Part { get; init; }

        public byte[]? Points { get; init; }
    }
}
