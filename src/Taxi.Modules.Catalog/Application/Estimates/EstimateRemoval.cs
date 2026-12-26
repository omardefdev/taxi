using Taxi.Modules.Catalog.Domain;

namespace Taxi.Modules.Catalog.Application.Estimates;

/// <summary>
/// Deletes the estimates that ended an hour ago, with the places of their riders, and the requests that count
/// no more. Several servers may do it at one moment.
/// </summary>
internal sealed class EstimateRemoval(IEstimateStore store, TimeProvider clock)
{
    /// <summary>One round.</summary>
    public Task RunAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        return store.RemoveAsync(now - EstimatedRoute.KnownAfterItsEnd, now - EstimateRequest.Window, cancellationToken);
    }
}
