using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Domain;

/// <summary>
/// One step of a trip, written with the change and never changed again: the database refuses it. The first row
/// of a trip is its creation, which has no step and no state before it. It is no record, because the texts say
/// something about a person.
/// </summary>
internal sealed class TripEvent
{
    public required Guid Id { get; init; }

    public required Guid TripId { get; init; }

    public TripStep? Step { get; init; }

    public TripState? FromState { get; init; }

    public required TripState ToState { get; init; }

    /// <summary>The version of the trip after the step.</summary>
    public required long RowVersion { get; init; }

    public required TripActorKind ActorKind { get; init; }

    /// <summary>Null for the system.</summary>
    public Guid? ActorId { get; init; }

    /// <summary>Who took the trip, who gave it back, or for whom staff acted.</summary>
    public Guid? DriverId { get; init; }

    /// <summary>The vehicle of an acceptance.</summary>
    public Guid? VehicleId { get; init; }

    /// <summary>Why the trip was cancelled or given back.</summary>
    public CancellationReason? Reason { get; init; }

    /// <summary>The text of "another reason", or why staff acted for the driver.</summary>
    public string? ReasonText { get; init; }

    /// <summary>Why the received cash is below the final fare.</summary>
    public string? LowerAmountReason { get; init; }

    public required DateTimeOffset HappenedAt { get; init; }
}
