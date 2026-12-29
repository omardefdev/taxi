namespace Taxi.Shared.Dispatch;

/// <summary>What a notification asks about the offers of a trip (PLAN-19 section 3.15).</summary>
public interface IOfferFacts
{
    /// <summary>
    /// The arrival time of the last offer of this trip to this driver. It is the one with which he took the trip, also
    /// before the module Dispatch has noted the acceptance. Null when there is no such offer, and when only the straight
    /// line was measured.
    /// </summary>
    Task<int?> FindArrivalSecondsAsync(Guid tripId, Guid driverId, CancellationToken cancellationToken);

    /// <summary>How an offer stands now, or null when nobody knows it.</summary>
    Task<OfferStanding?> FindStandingAsync(Guid offerId, CancellationToken cancellationToken);
}

/// <summary>How an offer stands.</summary>
/// <param name="IsWaiting">Whether its driver can still answer.</param>
/// <param name="WasReceived">Whether an app of the driver has read its card.</param>
public sealed record OfferStanding(bool IsWaiting, bool WasReceived);
