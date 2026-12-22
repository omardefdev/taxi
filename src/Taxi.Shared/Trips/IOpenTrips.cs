using Taxi.Shared.Requests;

namespace Taxi.Shared.Trips;

/// <summary>
/// Tells the other modules whether somebody is in a trip. The module Trips implements it with its
/// first trips. While nobody does, no account has an open trip.
/// </summary>
public interface IOpenTrips
{
    Task<bool> HasOpenTripAsync(AccountKind kind, Guid accountId, CancellationToken cancellationToken);
}
