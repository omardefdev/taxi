using Taxi.Modules.Trips.Domain;

namespace Taxi.Modules.Trips.Application;

/// <summary>Keeps the ratings. Nobody changes or deletes one.</summary>
internal interface IRatingStore
{
    /// <summary>The rating of a trip by its rider, or null.</summary>
    Task<Rating?> FindAsync(Guid tripId, CancellationToken cancellationToken);

    /// <summary>False says that the trip got its rating at the same moment, and nothing was stored.</summary>
    Task<bool> TryAddAsync(Rating rating, CancellationToken cancellationToken);

    /// <summary>The average of a driver from all his ratings, or null when he has too few (F-11 BR-7).</summary>
    Task<decimal?> FindAverageAsync(Guid driverId, CancellationToken cancellationToken);
}
