using Taxi.Modules.Catalog.Domain;

namespace Taxi.Modules.Catalog.Application.Estimates;

/// <summary>Where the estimates and the requests of the riders are kept.</summary>
internal interface IEstimateStore
{
    /// <summary>
    /// Counts one more request of a rider and gives null. When the rider has sent the most already, it counts
    /// nothing and gives the moment that has room again. Two requests at one moment are counted one after the other.
    /// </summary>
    Task<DateTimeOffset?> CountAsync(EstimateRequest request, CancellationToken cancellationToken);

    Task AddAsync(EstimatedRoute route, CancellationToken cancellationToken);

    /// <summary>One estimate of a rider, with its route, its service type and its version, only to read. Null for one of another rider.</summary>
    Task<EstimatedFare?> ReadAsync(Guid riderId, Guid id, CancellationToken cancellationToken);

    /// <summary>Deletes what ended at a moment or before, and the requests that were sent at a moment or before.</summary>
    Task RemoveAsync(DateTimeOffset endedUntil, DateTimeOffset sentUntil, CancellationToken cancellationToken);
}
