namespace Taxi.Shared.Trips;

/// <summary>
/// Tells who sees a driver on the map: the rider of the trip that he holds, in <c>Accepted</c>, <c>Arrived</c> and
/// <c>InProgress</c> alone (F-07 BR-4). The module Trips answers at the moment of the question, so ask it right before a
/// place goes out.
/// </summary>
public interface ITripFollowers
{
    /// <summary>The trip with its rider, or null when nobody may see the driver now.</summary>
    Task<TripFollower?> FindAsync(Guid driverId, CancellationToken cancellationToken);
}

/// <summary>A rider who follows a driver.</summary>
/// <param name="TripId">The trip of both.</param>
/// <param name="RiderId">The rider.</param>
public sealed record TripFollower(Guid TripId, Guid RiderId);
