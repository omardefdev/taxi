using Taxi.Modules.Tracking.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Settings;
using Taxi.Shared.Tracking;

namespace Taxi.Modules.Tracking.Application;

/// <summary>Counts what arrived of a driver (PLAN-09 section 3.15).</summary>
internal sealed class LocationReports(ILocationStore store, ISettings settings) : ILocationReports
{
    public async Task<LocationReport> CreateAsync(
        Guid driverId, DateTimeOffset from, DateTimeOffset to, TimeSpan? interval, CancellationToken cancellationToken)
    {
        var step = interval ?? TimeSpan.FromSeconds(await settings.GetAsync(TrackingSettings.InTripSeconds, cancellationToken));
        new Validation()
            .Require(from < to, "to", FieldError.Malformed)
            .Require(step > TimeSpan.Zero, "interval", FieldError.Malformed)
            .ThrowIfAny();
        var arrivals = await store.ArrivalsAsync(driverId, from, to, cancellationToken);
        return new(
            step,
            arrivals.Count,
            (int)((to - from) / step),
            arrivals.Count(arrival => arrival.IsMock),
            [.. Enum.GetValues<PointVerdict>().Select(verdict =>
                new LocationVerdict(verdict.ToString(), arrivals.Count(arrival => arrival.Verdict == verdict)))],
            [.. GapsOf([from, .. arrivals.Select(arrival => arrival.MeasuredAt), to], step * 1.5)],
            DelayOf(arrivals));
    }

    /// <summary>The two ends of the span count too, so a sending that began late or ended early shows as a gap.</summary>
    private static IEnumerable<LocationGap> GapsOf(IReadOnlyList<DateTimeOffset> times, TimeSpan longest) =>
        from pair in times.Zip(times.Skip(1))
        where pair.Second - pair.First > longest
        select new LocationGap(pair.First, pair.Second);

    private static LocationDelay? DelayOf(IReadOnlyList<Arrival> arrivals)
    {
        if (arrivals.Count == 0)
        {
            return null;
        }

        var delays = arrivals.Select(arrival => arrival.ReceivedAt - arrival.MeasuredAt).Order().ToList();
        return new(delays[0], At(50), At(95), delays[^1]);

        // The smallest delay that this share of the points does not exceed.
        TimeSpan At(int percent) => delays[((delays.Count * percent) + 99) / 100 - 1];
    }
}
