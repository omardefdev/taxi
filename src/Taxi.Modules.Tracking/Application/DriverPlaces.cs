using Taxi.Modules.Tracking.Domain;
using Taxi.Shared.Primitives;
using Taxi.Shared.Settings;
using Taxi.Shared.Tracking;

namespace Taxi.Modules.Tracking.Application;

/// <summary>Answers the questions of the other modules about the drivers (F-06 section 5, F-07 section 5).</summary>
internal sealed class DriverPlaces(INewestPoints newest, ILocationStore table, ISettings settings, TimeProvider clock)
    : IDriverPlaces, IDriverLocator, IDriverPresence
{
    /// <summary>A driver who arrives has sent his place within this time.</summary>
    private static readonly TimeSpan Fresh = TimeSpan.FromSeconds(60);

    public async Task<GeoPoint?> FindNewestAsync(Guid driverId, CancellationToken cancellationToken)
    {
        var since = clock.GetUtcNow() - Fresh;
        return await FindAsync(driverId, since, cancellationToken) is { } point && point.CountsAt >= since ? point.Place : null;
    }

    public async Task<DriverPlace?> FindLastAsync(Guid driverId, CancellationToken cancellationToken) =>
        await FindAsync(driverId, clock.GetUtcNow() - Fresh, cancellationToken) is { } point
            ? new() { Place = point.Place, At = point.CountsAt }
            : null;

    public async Task<IReadOnlyDictionary<Guid, DriverPresence>> FindAsync(
        IReadOnlyCollection<Guid> drivers, CancellationToken cancellationToken)
    {
        var since = await PresentSinceAsync(cancellationToken);
        return (await FindAsync(drivers, since, cancellationToken))
            .ToDictionary(pair => pair.Key, pair => new DriverPresence(pair.Value.CountsAt, pair.Value.CountsAt >= since));
    }

    public async Task<IReadOnlyList<NearDriver>> FindPresentAsync(
        GeoPoint point, int withinMetres, int most, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(withinMetres);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(most);
        var since = await PresentSinceAsync(cancellationToken);
        var found = await newest.FindNearAsync(point, withinMetres, most, since)
            ?? (await table.FindNearAsync(point, withinMetres, most, since, cancellationToken)).ToDictionary(ping => ping.DriverId, NewestPoint.Of);
        return [.. found.Select(pair => new NearDriver { DriverId = pair.Key, Place = pair.Value.Place, Metres = point.MetresTo(pair.Value.Place) })
            .Where(driver => driver.Metres <= withinMetres).OrderBy(driver => driver.Metres).ThenBy(driver => driver.DriverId)];
    }

    public async Task<IReadOnlyList<LocatedDriver>?> ListAsync(TimeSpan oldest, CancellationToken cancellationToken)
    {
        var present = await PresentSinceAsync(cancellationToken);
        return (await newest.ListAsync(clock.GetUtcNow() - oldest))?.Select(pair => new LocatedDriver
        {
            DriverId = pair.Key,
            Place = pair.Value.Place,
            At = pair.Value.CountsAt,
            IsPresent = pair.Value.CountsAt >= present,
        }).ToList();
    }

    private async Task<DateTimeOffset> PresentSinceAsync(CancellationToken cancellationToken) =>
        clock.GetUtcNow() - TimeSpan.FromSeconds(await settings.GetAsync(TrackingSettings.PresenceSeconds, cancellationToken));

    private async Task<NewestPoint?> FindAsync(Guid driverId, DateTimeOffset recent, CancellationToken cancellationToken) =>
        (await FindAsync([driverId], recent, cancellationToken)).GetValueOrDefault(driverId);

    /// <summary>
    /// The newest point of each driver. The store is believed when it says that a point is recent. A driver of whom it
    /// knows only an old point, or none, is looked up in the table: the store may have been away when he sent his last
    /// points, and nobody is called silent for that.
    /// </summary>
    private async Task<Dictionary<Guid, NewestPoint>> FindAsync(
        IReadOnlyCollection<Guid> drivers, DateTimeOffset recent, CancellationToken cancellationToken)
    {
        var found = (await newest.FindAsync(drivers) ?? new Dictionary<Guid, NewestPoint>())
            .Where(pair => pair.Value.CountsAt >= recent).ToDictionary();
        var others = drivers.Where(driver => !found.ContainsKey(driver)).ToHashSet();
        if (others.Count > 0)
        {
            foreach (var ping in await table.FindNewestAsync(others, cancellationToken))
            {
                found[ping.DriverId] = NewestPoint.Of(ping);
            }
        }

        return found;
    }
}
