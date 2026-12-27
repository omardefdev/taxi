using Taxi.Shared.Trips;

namespace Taxi.Modules.Payments.Domain;

/// <summary>
/// The payment of a completed trip (F-09). A trip has one. It is never changed and never deleted: a mistake is
/// corrected at the handover of the cash (F-09 BR-6).
/// </summary>
internal sealed class Payment
{
    public required Guid Id { get; init; }

    public required Guid TripId { get; init; }

    public required Guid RiderId { get; init; }

    public required Guid DriverId { get; init; }

    public required PaymentMethod Method { get; init; }

    public required PaymentStatus Status { get; init; }

    /// <summary>The final fare of the trip.</summary>
    public required decimal DueAmount { get; init; }

    /// <summary>What the driver received.</summary>
    public required decimal ReceivedAmount { get; init; }

    /// <summary>The due amount less the received one. It blocks nobody (F-09 BR-4).</summary>
    public required decimal UncollectedAmount { get; init; }

    /// <summary>One currency for the three amounts.</summary>
    public required string Currency { get; init; }

    public required DateTimeOffset ConfirmedAt { get; init; }

    /// <summary>The driver, or a staff member who helped him.</summary>
    public required TripActorKind ConfirmedByKind { get; init; }

    public required Guid ConfirmedById { get; init; }
}

/// <summary>Where a payment is. Cash has no other state: it is there when the driver says so.</summary>
internal enum PaymentStatus
{
    Confirmed,
}
