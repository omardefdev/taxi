using Taxi.Shared.Primitives;
using Taxi.Shared.Tracking;

namespace Taxi.Modules.Tracking.Application;

/// <summary>Answers from the stored points. PLAN-17 moves the answer to its fast store.</summary>
internal sealed class DriverPlaces(ILocationStore store, TimeProvider clock) : IDriverPlaces
{
    private static readonly TimeSpan Fresh = TimeSpan.FromSeconds(60);

    public Task<GeoPoint?> FindNewestAsync(Guid driverId, CancellationToken cancellationToken) =>
        store.FindNewestAsync(driverId, clock.GetUtcNow(), Fresh, cancellationToken);
}
