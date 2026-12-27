using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Tracking.Application;
using Taxi.Modules.Tracking.Domain;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Tracking.Infrastructure;

/// <summary>Keeps the points in <c>tracking.location_pings</c>.</summary>
internal sealed class LocationStore(TrackingDbContext context) : ILocationStore
{
    /// <summary>
    /// One statement, so a group is stored whole or not at all, and the key of the table decides what
    /// is known. The points go in the order of their key: two groups with the same points then wait
    /// for each other and never block each other.
    /// </summary>
    public async Task<IReadOnlyList<PingKey>> AddAsync(IReadOnlyCollection<LocationPing> pings, CancellationToken cancellationToken)
    {
        var drivers = pings.Select(ping => ping.DriverId).ToArray();
        var measured = pings.Select(ping => ping.MeasuredAt.ToUniversalTime()).ToArray();
        var latitudes = pings.Select(ping => ping.Place.Lat).ToArray();
        var longitudes = pings.Select(ping => ping.Place.Lng).ToArray();
        var accuracies = pings.Select(ping => ping.AccuracyMetres).ToArray();
        var speeds = pings.Select(ping => ping.SpeedMetresPerSecond).ToArray();
        var directions = pings.Select(ping => ping.DirectionDegrees).ToArray();
        var mocks = pings.Select(ping => ping.IsMock).ToArray();
        var sent = pings.Select(ping => ping.SentAt.ToUniversalTime()).ToArray();
        var received = pings.Select(ping => ping.ReceivedAt.ToUniversalTime()).ToArray();
        var moments = pings.Select(ping => ping.CountsAt.ToUniversalTime()).ToArray();
        var verdicts = pings.Select(ping => ping.Verdict.ToString()).ToArray();
        return await context.Database.SqlQuery<PingKey>(
            $"""
            INSERT INTO tracking.location_pings
                (driver_id, measured_at, place, accuracy_metres, speed_metres_per_second, direction_degrees, is_mock, sent_at, received_at,
                    counts_at, verdict)
            SELECT driver_id, measured_at, ST_SetSRID(ST_MakePoint(longitude, latitude), 4326)::geography,
                accuracy, speed, direction, is_mock, sent_at, received_at, counts_at, verdict
            FROM unnest({drivers}, {measured}, {latitudes}, {longitudes}, {accuracies}, {speeds}, {directions}, {mocks}, {sent}, {received},
                    {moments}, {verdicts})
                AS point (driver_id, measured_at, latitude, longitude, accuracy, speed, direction, is_mock, sent_at, received_at,
                    counts_at, verdict)
            ORDER BY driver_id, measured_at
            ON CONFLICT (driver_id, measured_at) DO NOTHING
            RETURNING driver_id, measured_at
            """).ToListAsync(cancellationToken);
    }

    public async Task<GeoPoint?> FindNewestAsync(Guid driverId, DateTimeOffset now, TimeSpan oldest, CancellationToken cancellationToken) =>
        (await context.LocationPings
            .Where(ping => ping.DriverId == driverId && ping.ReceivedAt >= now - oldest && !ping.IsMock
                && ping.SentAt - ping.MeasuredAt <= ping.ReceivedAt - (now - oldest))
            .OrderByDescending(ping => ping.MeasuredAt)
            .Select(ping => new { ping.Place })
            .FirstOrDefaultAsync(cancellationToken))?.Place;

    public async Task<IReadOnlyList<Arrival>> ArrivalsAsync(
        Guid driverId, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken) =>
        await context.LocationPings
            .Where(ping => ping.DriverId == driverId && ping.MeasuredAt >= from && ping.MeasuredAt < to)
            .OrderBy(ping => ping.MeasuredAt)
            .Select(ping => new Arrival(ping.MeasuredAt, ping.ReceivedAt, ping.IsMock, ping.Verdict))
            .ToListAsync(cancellationToken);
}
