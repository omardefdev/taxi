using Taxi.Shared.Catalog;
using Taxi.Shared.Events;
using Taxi.Shared.Primitives;

namespace Taxi.Shared.Trips;

// What the other modules hear of a trip (PLAN-16 section 3.15). The trip is the ordering key, and its row
// version the sequence. None of these holds a place, a line, the text of a reason, a name, a phone number or
// a trip code: an event is stored for days, and every module can read it.

/// <summary>T-01: a rider requested a trip, and it looks for a driver.</summary>
public sealed record TripSearchStarted(Guid TripId, Guid RiderId, Guid ServiceTypeId, DispatchMode DispatchMode) : IDomainEvent
{
    public static string EventName => "trips.trip.search_started.v1";
}

/// <summary>T-03: a driver took the trip.</summary>
public sealed record TripAccepted(Guid TripId, Guid RiderId, Guid DriverId, Guid VehicleId) : IDomainEvent
{
    public static string EventName => "trips.trip.accepted.v1";
}

/// <summary>T-04: the search ended without a driver.</summary>
public sealed record TripNoDriverFound(Guid TripId, Guid RiderId) : IDomainEvent
{
    public static string EventName => "trips.trip.no_driver_found.v1";
}

/// <summary>T-05: the driver is at the pickup point.</summary>
public sealed record TripDriverArrived(Guid TripId, Guid RiderId, Guid DriverId) : IDomainEvent
{
    public static string EventName => "trips.trip.driver_arrived.v1";
}

/// <summary>T-06: the ride began.</summary>
public sealed record TripStarted(Guid TripId, Guid RiderId, Guid DriverId) : IDomainEvent
{
    public static string EventName => "trips.trip.started.v1";
}

/// <summary>T-07: the ride ended, and the final fare is due.</summary>
public sealed record TripEnded(Guid TripId, Guid RiderId, Guid DriverId, Money FinalFare) : IDomainEvent
{
    public static string EventName => "trips.trip.ended.v1";
}

/// <summary>T-08: the cash is there. The module Payments makes the payment of it.</summary>
/// <param name="TripId">The trip.</param>
/// <param name="RiderId">Its rider.</param>
/// <param name="DriverId">Its driver.</param>
/// <param name="Method">How it was paid.</param>
/// <param name="Due">The final fare.</param>
/// <param name="Received">What the driver received.</param>
/// <param name="Uncollected">The final fare less the received amount.</param>
/// <param name="ConfirmedBy">The driver, or the staff member who helped.</param>
public sealed record TripCompleted(
    Guid TripId, Guid RiderId, Guid DriverId, PaymentMethod Method, Money Due, Money Received, Money Uncollected, TripActor ConfirmedBy)
    : IDomainEvent
{
    public static string EventName => "trips.trip.completed.v1";
}

/// <summary>T-09: the trip ended before its start.</summary>
/// <param name="TripId">The trip.</param>
/// <param name="RiderId">Its rider.</param>
/// <param name="DriverId">The driver who held it, or null.</param>
/// <param name="CancelledBy">The rider or the staff member.</param>
/// <param name="Reason">The code of the reason. Its text is not here.</param>
/// <param name="StateBefore">Where the trip was.</param>
public sealed record TripCancelled(
    Guid TripId, Guid RiderId, Guid? DriverId, TripActor CancelledBy, CancellationReason Reason, TripState StateBefore) : IDomainEvent
{
    public static string EventName => "trips.trip.cancelled.v1";
}

/// <summary>T-09 by the driver: the trip looks for another one, and never for this one again.</summary>
public sealed record TripReturnedToSearch(Guid TripId, Guid RiderId, Guid DriverId, CancellationReason Reason) : IDomainEvent
{
    public static string EventName => "trips.trip.returned_to_search.v1";
}

/// <summary>Staff should look at a trip. Its state did not change.</summary>
public sealed record TripAttentionNeeded(Guid TripId, TripAttention Reason) : IDomainEvent
{
    public static string EventName => "trips.trip.attention_needed.v1";
}
