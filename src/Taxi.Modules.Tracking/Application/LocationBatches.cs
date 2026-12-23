using Taxi.Modules.Tracking.Domain;

namespace Taxi.Modules.Tracking.Application;

/// <summary>What the server did with a batch. Both kinds of points are safe on the server.</summary>
/// <param name="NewPoints">The points that were stored now.</param>
/// <param name="KnownPoints">The points that the server had already, or that were in the batch twice.</param>
internal sealed record LocationsReceived(int NewPoints, int KnownPoints);

/// <summary>
/// The first receiver of the locations (PLAN-09 section 3.4). It stores every point once and judges
/// none: the checks of F-07 BR-2, the last location and the presence come with PLAN-17.
/// </summary>
internal sealed class LocationBatches(ILocationStore store)
{
    public async Task<LocationsReceived> ReceiveAsync(IReadOnlyCollection<LocationPing> pings, CancellationToken cancellationToken)
    {
        var added = await store.AddAsync(pings, cancellationToken);
        return new(added, pings.Count - added);
    }
}
