using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Tracking.Application;
using Taxi.Modules.Tracking.Domain;

namespace Taxi.Modules.Tracking.Infrastructure;

/// <summary>Reads traces from <c>tracking.location_pings</c>.</summary>
internal sealed class TraceStore(TrackingDbContext context) : ITraceStore
{
    /// <summary>The index of the newest place has the accepted points of a driver by the moment that counts.</summary>
    public async Task<IReadOnlyList<TracePoint>> ReadAsync(
        Guid driverId, DateTimeOffset after, DateTimeOffset until, CancellationToken cancellationToken)
    {
        var (from, to) = (Moment.NextMillisecond(after), Moment.NextMillisecond(until));
        var points = await context.LocationPings
            .Where(ping => ping.DriverId == driverId && ping.Verdict == PointVerdict.Accepted && ping.CountsAt >= from && ping.CountsAt < to)
            .OrderBy(ping => ping.MeasuredAt)
            .Select(ping => new { ping.Place, ping.CountsAt, ping.MeasuredAt, ping.AccuracyMetres })
            .ToListAsync(cancellationToken);
        return points.ConvertAll(point => new TracePoint
        {
            Place = point.Place,
            CountsAt = Moment.InMilliseconds(point.CountsAt),
            MeasuredAt = point.MeasuredAt,
            AccuracyMetres = point.AccuracyMetres ?? TracePoint.UnknownAccuracyMetres,
        });
    }
}
