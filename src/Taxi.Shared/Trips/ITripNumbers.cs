namespace Taxi.Shared.Trips;

/// <summary>Tells the number of a trip, which people say to each other in place of its identifier.</summary>
public interface ITripNumbers
{
    /// <summary>The number, or null when nobody knows the trip.</summary>
    Task<long?> FindAsync(Guid tripId, CancellationToken cancellationToken);
}
