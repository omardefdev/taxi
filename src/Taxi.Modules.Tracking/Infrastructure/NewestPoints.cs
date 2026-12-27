using System.Globalization;
using StackExchange.Redis;
using Taxi.Modules.Tracking.Application;
using Taxi.Modules.Tracking.Domain;
using Taxi.Persistence.Store;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Tracking.Infrastructure;

/// <summary>
/// Keeps the newest points in the fast store, in three keys. <c>tracking:places</c> is the index of the places,
/// <c>tracking:moments</c> has the moment of each driver as its score, and <c>tracking:points</c> has everything of the
/// point. A driver is in all three or in none, except that the index takes no place near a pole.
/// </summary>
/// <remarks>Each question is one script, so nobody reads a driver between two of his keys.</remarks>
internal sealed class NewestPoints(FastStore store, TimeProvider clock) : INewestPoints
{
    /// <summary>The index of the store ends here, in degrees of latitude.</summary>
    private const double LastLatitude = 85.05;

    /// <summary>
    /// The driver, the moment, the time of the measurement, the point, its longitude and latitude or nothing, the
    /// oldest moment that stays, and the seconds after which the keys go when nobody writes.
    /// </summary>
    private const string Put =
        """
        local last = redis.call('ZSCORE', KEYS[2], ARGV[1])
        if last and tonumber(last) > tonumber(ARGV[2]) then
            return 0
        end
        if last and tonumber(last) == tonumber(ARGV[2]) then
            local known = redis.call('HGET', KEYS[3], ARGV[1])
            if known and tonumber(string.match(known, '^%S+ (%S+)')) >= tonumber(ARGV[3]) then
                return 0
            end
        end
        redis.call('ZADD', KEYS[2], ARGV[2], ARGV[1])
        redis.call('HSET', KEYS[3], ARGV[1], ARGV[4])
        if ARGV[5] == '' then
            redis.call('ZREM', KEYS[1], ARGV[1])
        else
            redis.call('GEOADD', KEYS[1], ARGV[5], ARGV[6], ARGV[1])
        end
        for _, gone in ipairs(redis.call('ZRANGEBYSCORE', KEYS[2], '-inf', '(' .. ARGV[7], 'LIMIT', 0, 100)) do
            redis.call('ZREM', KEYS[1], gone)
            redis.call('ZREM', KEYS[2], gone)
            redis.call('HDEL', KEYS[3], gone)
        end
        for _, key in ipairs(KEYS) do
            redis.call('EXPIRE', key, ARGV[8])
        end
        return 1
        """;

    /// <summary>The first moment.</summary>
    private const string Since =
        """
        local found = {}
        for _, driver in ipairs(redis.call('ZRANGEBYSCORE', KEYS[2], ARGV[1], '+inf')) do
            found[#found + 1] = driver
            found[#found + 1] = redis.call('HGET', KEYS[3], driver)
        end
        return found
        """;

    /// <summary>The longitude, the latitude, the metres, the first moment, and the most drivers.</summary>
    private const string Near =
        """
        local found = {}
        for _, driver in ipairs(redis.call('GEOSEARCH', KEYS[1], 'FROMLONLAT', ARGV[1], ARGV[2], 'BYRADIUS', ARGV[3], 'm', 'ASC')) do
            if #found == 2 * tonumber(ARGV[5]) then
                break
            end
            local moment = redis.call('ZSCORE', KEYS[2], driver)
            if moment and tonumber(moment) >= tonumber(ARGV[4]) then
                found[#found + 1] = driver
                found[#found + 1] = redis.call('HGET', KEYS[3], driver)
            end
        end
        return found
        """;

    private static readonly RedisKey[] Keys = ["tracking:places", "tracking:moments", "tracking:points"];

    public async Task<bool?> PutAsync(Guid driverId, NewestPoint point)
    {
        var oldest = OldestMoment();
        if (point.CountsAt < oldest)
        {
            return store.IsThere ? false : null;
        }

        var isOnTheMap = Math.Abs(point.Place.Lat) <= LastLatitude;
        var done = await store.AskAsync(keys => keys.ScriptEvaluateAsync(Put, Keys,
        [
            Name(driverId), Text(MomentOf(point.CountsAt)), Text(MomentOf(point.MeasuredAt)), Write(point),
            isOnTheMap ? Text(point.Place.Lng) : "", isOnTheMap ? Text(point.Place.Lat) : "",
            Text(MomentOf(oldest)), Text((long)INewestPoints.Kept.TotalSeconds),
        ]));
        return done is null ? null : (int)done == 1;
    }

    public async Task<IReadOnlyDictionary<Guid, NewestPoint>?> FindAsync(IReadOnlyCollection<Guid> drivers)
    {
        if (drivers.Count == 0)
        {
            return new Dictionary<Guid, NewestPoint>();
        }

        var asked = drivers.Distinct().ToArray();
        var points = await store.AskAsync(keys => keys.HashGetAsync(Keys[2], [.. asked.Select(driver => (RedisValue)Name(driver))]));
        return points is null ? null : Kept(asked.Zip(points, (driver, point) => (driver, (string?)point)));
    }

    public Task<IReadOnlyDictionary<Guid, NewestPoint>?> ListAsync(DateTimeOffset since) =>
        RunAsync(Since, Text(MomentOf(since)));

    public Task<IReadOnlyDictionary<Guid, NewestPoint>?> FindNearAsync(
        GeoPoint point, int withinMetres, int most, DateTimeOffset since) =>
        // The store rounds a place by less than a metre, and its earth is a little larger than ours.
        RunAsync(
            Near,
            Text(point.Lng),
            Text(Math.Clamp(point.Lat, -LastLatitude, LastLatitude)),
            Text((withinMetres * 1.001) + 1),
            Text(MomentOf(since)),
            Text(most));

    private async Task<IReadOnlyDictionary<Guid, NewestPoint>?> RunAsync(string script, params RedisValue[] values)
    {
        var found = await store.AskAsync(keys => keys.ScriptEvaluateAsync(script, Keys, values));
        return found is null
            ? null
            : Kept(((string?[])found!).Chunk(2).Select(pair => (Guid.ParseExact(pair[0]!, "N"), pair[1])));
    }

    /// <summary>Leaves out the ones without a point, and those whose place should be gone.</summary>
    private Dictionary<Guid, NewestPoint> Kept(IEnumerable<(Guid Driver, string? Point)> found)
    {
        var oldest = OldestMoment();
        return found.Where(pair => pair.Point is not null).Select(pair => (pair.Driver, Point: Read(pair.Point!)))
            .Where(pair => pair.Point.CountsAt >= oldest).ToDictionary(pair => pair.Driver, pair => pair.Point);
    }

    private DateTimeOffset OldestMoment() => clock.GetUtcNow() - INewestPoints.Kept;

    private static string Name(Guid driver) => driver.ToString("N");

    /// <summary>Microseconds since 1970. A score of the store has them without a loss for the next two hundred years.</summary>
    private static long MomentOf(DateTimeOffset time) => (time - DateTimeOffset.UnixEpoch).Ticks / TimeSpan.TicksPerMicrosecond;

    private static DateTimeOffset TimeOf(string moment) =>
        DateTimeOffset.UnixEpoch.AddTicks(long.Parse(moment, CultureInfo.InvariantCulture) * TimeSpan.TicksPerMicrosecond);

    /// <summary>The numbers of a point with a space between them, and a line for one that it does not have.</summary>
    private static string Write(NewestPoint point) => string.Join(
        ' ',
        Text(MomentOf(point.CountsAt)), Text(MomentOf(point.MeasuredAt)), Text(point.Place.Lat), Text(point.Place.Lng), Text(point.AccuracyMetres),
        TextOrNone(point.SpeedMetresPerSecond), TextOrNone(point.DirectionDegrees));

    private static NewestPoint Read(string text)
    {
        var parts = text.Split(' ');
        return new()
        {
            CountsAt = TimeOf(parts[0]),
            MeasuredAt = TimeOf(parts[1]),
            Place = new(Number(parts[2]), Number(parts[3])),
            AccuracyMetres = int.Parse(parts[4], CultureInfo.InvariantCulture),
            SpeedMetresPerSecond = NumberOrNone(parts[5]),
            DirectionDegrees = NumberOrNone(parts[6]),
        };
    }

    private static string Text<T>(T number)
        where T : IFormattable => number.ToString(null, CultureInfo.InvariantCulture);

    private static string TextOrNone(double? number) => number is { } value ? Text(value) : "-";

    private static double Number(string text) => double.Parse(text, CultureInfo.InvariantCulture);

    private static double? NumberOrNone(string text) => text == "-" ? null : Number(text);
}
