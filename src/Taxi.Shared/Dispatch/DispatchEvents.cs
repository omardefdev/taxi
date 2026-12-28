using Taxi.Shared.Events;

namespace Taxi.Shared.Dispatch;

/// <summary>
/// A driver who is online was present and is silent now. It is published once for each silence. The driver is the
/// ordering key.
/// </summary>
public sealed record DriverPresenceEnded(Guid DriverId) : IDomainEvent
{
    public static string EventName => "dispatch.driver.presence_ended.v1";
}

/// <summary>
/// A driver got an offer of a trip. It is published once for each offer, and it holds no place. The offer is the
/// ordering key.
/// </summary>
/// <param name="OfferId">The offer.</param>
/// <param name="TripId">The trip.</param>
/// <param name="DriverId">The driver.</param>
/// <param name="ArrivalSeconds">The arrival time, or null when the route service did not answer.</param>
/// <param name="Deadline">From this moment on the server takes no answer.</param>
public sealed record OfferSent(Guid OfferId, Guid TripId, Guid DriverId, int? ArrivalSeconds, DateTimeOffset Deadline) : IDomainEvent
{
    public static string EventName => "dispatch.offer.sent.v1";
}

/// <summary>
/// A trip in the mode <c>Manual</c> waits for a staff member who chooses its driver. It is published once for each
/// search. The trip is the ordering key.
/// </summary>
public sealed record TripAssignmentNeeded(Guid TripId) : IDomainEvent
{
    public static string EventName => "dispatch.trip.assignment_needed.v1";
}
