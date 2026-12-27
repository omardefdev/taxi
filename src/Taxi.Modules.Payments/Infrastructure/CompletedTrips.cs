using Taxi.Modules.Payments.Domain;
using Taxi.Shared.Events;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Payments.Infrastructure;

/// <summary>
/// Makes the payment of a trip whose cash was confirmed. The inbox lets an event through once, and the save
/// comes with its note there.
/// </summary>
internal sealed class CompletedTrips(PaymentsDbContext context) : IHandles<TripCompleted>
{
    public Task HandleAsync(EventEnvelope<TripCompleted> envelope, CancellationToken cancellationToken)
    {
        var trip = envelope.Data;
        context.Payments.Add(new()
        {
            Id = Guid.CreateVersion7(envelope.OccurredAt),
            TripId = trip.TripId,
            RiderId = trip.RiderId,
            DriverId = trip.DriverId,
            Method = trip.Method,
            Status = PaymentStatus.Confirmed,
            DueAmount = trip.Due.Amount,
            ReceivedAmount = trip.Received.Amount,
            UncollectedAmount = trip.Uncollected.Amount,
            Currency = trip.Due.Currency,
            ConfirmedAt = envelope.OccurredAt,
            ConfirmedByKind = trip.ConfirmedBy.Kind,
            ConfirmedById = trip.ConfirmedBy.AccountId ?? throw new InvalidOperationException("Nobody confirmed the cash of a completed trip."),
        });
        return Task.CompletedTask;
    }
}
