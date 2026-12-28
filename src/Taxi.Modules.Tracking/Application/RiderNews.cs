using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Taxi.Modules.Tracking.Domain;
using Taxi.Shared.Realtime;
using Taxi.Shared.Tracking;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Tracking.Application;

/// <summary>
/// Shows a rider where the driver is (PLAN-17 section 3.12). The points are stored by then, so a failure here costs the
/// rider one message and the driver nothing.
/// </summary>
internal sealed partial class RiderNews(IServiceScopeFactory scopes, ILogger<RiderNews> logger)
{
    /// <param name="driverId">The driver.</param>
    /// <param name="point">A point that was stored a moment ago.</param>
    /// <param name="isNewest">Whether it is the newest one of the driver, or null when the fast store could not say it.</param>
    public async Task TellAsync(Guid driverId, NewestPoint point, bool? isNewest)
    {
        if (isNewest == false)
        {
            return;
        }

        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var services = scope.ServiceProvider;
            if (isNewest is null && !await IsNewestAsync(services.GetRequiredService<ILocationStore>(), driverId, point))
            {
                return;
            }

            // The last question before the message: after the step that ends the ride nobody is told any more.
            if (await services.GetRequiredService<ITripFollowers>().FindAsync(driverId, CancellationToken.None) is not { } follower)
            {
                return;
            }

            await services.GetRequiredService<IRealtimeSender>().SendNowAsync(
                RealtimeReceiver.Rider(follower.RiderId),
                RealtimeSubject.Trip(follower.TripId, Moment.Of(point.CountsAt)),
                new DriverLocationUpdated { Place = point.Place, DirectionDegrees = point.DirectionDegrees, At = point.CountsAt },
                CancellationToken.None);
        }
#pragma warning disable CA1031 // The next point brings the next message, and the rider can read the place too.
        catch (Exception failure)
#pragma warning restore CA1031
        {
            LogFailed(logger, failure);
        }
    }

    private static async Task<bool> IsNewestAsync(ILocationStore table, Guid driverId, NewestPoint point) =>
        (await table.FindNewestAsync([driverId], CancellationToken.None)).SingleOrDefault() is { } newest
        && (newest.CountsAt, newest.MeasuredAt) == (point.CountsAt, point.MeasuredAt);

    [LoggerMessage(Level = LogLevel.Warning, Message = "A rider could not be told of the new place of a driver")]
    private static partial void LogFailed(ILogger logger, Exception failure);
}
