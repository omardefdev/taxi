namespace Taxi.Shared.Trips;

/// <summary>
/// The nine states of a trip in the first release, by the names of the glossary (docs/spec/05-trip-lifecycle.md
/// section 1). Only the module Trips moves a trip from one to another.
/// </summary>
public enum TripState
{
    /// <summary>The rider confirmed the request. The search follows in the same transaction, so nobody reads a trip in it.</summary>
    Requested,

    /// <summary>The trip looks for a driver.</summary>
    Searching,

    /// <summary>The driver is on the way to the rider.</summary>
    Accepted,

    /// <summary>The driver waits at the pickup point.</summary>
    Arrived,

    /// <summary>The rider is in the vehicle.</summary>
    InProgress,

    /// <summary>The final fare is due.</summary>
    AwaitingPayment,

    /// <summary>The driver has the cash. An end state.</summary>
    Completed,

    /// <summary>Stopped before the start. An end state.</summary>
    Cancelled,

    /// <summary>Nobody took the trip. An end state.</summary>
    NoDriverFound,
}
