using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;

namespace Taxi.Shared.Trips;

/// <summary>
/// What the search for a driver asks of a trip, and how it ends (PLAN-16 section 3.8). The module Dispatch
/// calls it. The answers are values, because the caller turns them into codes of its own.
/// </summary>
public interface ITripDispatch
{
    /// <summary>What the search needs, or null for a trip that does not search. An unknown trip does not search.</summary>
    Task<TripSearch?> FindSearchAsync(Guid tripId, CancellationToken cancellationToken);

    /// <summary>
    /// Gives a trip its driver with a vehicle. Whether the driver is online, near and of the right service type
    /// is not asked here, and neither is whether the vehicle is switched on.
    /// </summary>
    Task<AcceptOutcome> AcceptAsync(Guid tripId, Guid driverId, Guid vehicleId, CancellationToken cancellationToken);

    /// <summary>Ends a search that found nobody.</summary>
    Task<EndSearchOutcome> EndSearchAsync(Guid tripId, CancellationToken cancellationToken);
}

/// <summary>
/// A trip that searches: what the search needs, and what the card of an offer shows. It is no record, because a record
/// would write the two points into every log line that names it. Nobody stores them.
/// </summary>
public sealed class TripSearch
{
    public required Guid TripId { get; init; }

    /// <summary>
    /// The version of the trip. Nothing changes a trip while it searches, so this number belongs to this search alone, and
    /// an event of the trip with a greater one came after its start.
    /// </summary>
    public required long Version { get; init; }

    public required GeoPoint Pickup { get; init; }

    public required GeoPoint Dropoff { get; init; }

    /// <summary>The length of the planned route.</summary>
    public required int PlannedMetres { get; init; }

    /// <summary>The time of the planned route.</summary>
    public required int PlannedSeconds { get; init; }

    public required Money EstimatedFare { get; init; }

    public required PaymentMethod PaymentMethod { get; init; }

    public required Guid ServiceTypeId { get; init; }

    /// <summary>The names of the service type at the moment of the request.</summary>
    public required RecordNames ServiceType { get; init; }

    /// <summary>How many passengers the service type takes.</summary>
    public required int Capacity { get; init; }

    /// <summary>The mode of the service type at the moment of the request.</summary>
    public required DispatchMode Mode { get; init; }

    /// <summary>The request, or the last time that a driver gave the trip back.</summary>
    public required DateTimeOffset Since { get; init; }

    /// <summary>They never get this trip again.</summary>
    public required IReadOnlyList<Guid> DriversWhoGaveItBack { get; init; }
}

/// <summary>What became of an acceptance.</summary>
public enum AcceptOutcome
{
    /// <summary>The driver has the trip.</summary>
    Done,

    /// <summary>Another driver has it, or it ended, or nobody knows it.</summary>
    NotSearching,

    /// <summary>The driver holds another trip.</summary>
    DriverHoldsAnotherTrip,

    /// <summary>The driver gave this trip back before.</summary>
    DriverGaveItBack,

    /// <summary>No vehicle has this identifier.</summary>
    VehicleUnknown,
}

/// <summary>What became of the end of a search.</summary>
public enum EndSearchOutcome
{
    /// <summary>The trip is in <see cref="TripState.NoDriverFound"/>.</summary>
    Done,

    /// <summary>A driver has it, or it ended, or nobody knows it.</summary>
    NotSearching,
}
