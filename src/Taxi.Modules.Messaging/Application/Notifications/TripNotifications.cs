using Taxi.Modules.Messaging.Domain;
using Taxi.Shared.Dispatch;
using Taxi.Shared.Events;
using Taxi.Shared.Identity;
using Taxi.Shared.Requests;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Messaging.Application.Notifications;

/// <summary>
/// The steps of a trip that its rider or its driver should hear of (PLAN-19 section 3.1). Nobody is told of what he did
/// himself. No handler here fails because of something that it does not know.
/// </summary>
internal sealed class TripNotifications(NotificationStart start, Questions questions, IAccountContacts accounts, IOfferFacts offers)
    : IHandles<TripAccepted>, IHandles<TripDriverArrived>, IHandles<TripStarted>, IHandles<TripEnded>, IHandles<TripCompleted>,
        IHandles<TripNoDriverFound>, IHandles<TripReturnedToSearch>, IHandles<TripCancelled>
{
    public async Task HandleAsync(EventEnvelope<TripAccepted> envelope, CancellationToken cancellationToken)
    {
        var (trip, driver) = (envelope.Data.TripId, envelope.Data.DriverId);
        var contact = await questions.AskAsync(
            "the name of the driver", ending => accounts.FindAsync(AccountKind.Driver, driver, ending), cancellationToken);
        var arrival = await questions.AskAsync(
            "the arrival time", async ending => (object?)await offers.FindArrivalSecondsAsync(trip, driver, ending), cancellationToken);
        await start.BeginAsync(
            NotificationKinds.TripAccepted,
            Beginning.Of(
                envelope,
                envelope.Data.RiderId,
                trip,
                (NotificationKinds.DriverName, contact.Value?.FirstName is { Length: > 0 and <= NotificationKinds.LongestName } name
                    ? TextForms.Same(name)
                    : null),
                (NotificationKinds.MinutesLeft, arrival.Value is int seconds ? TextForms.Arrival(seconds) : null)),
            cancellationToken);
    }

    public Task HandleAsync(EventEnvelope<TripDriverArrived> envelope, CancellationToken cancellationToken) =>
        start.BeginAsync(
            NotificationKinds.DriverArrived, Beginning.Of(envelope, envelope.Data.RiderId, envelope.Data.TripId), cancellationToken);

    public Task HandleAsync(EventEnvelope<TripStarted> envelope, CancellationToken cancellationToken) =>
        start.BeginAsync(
            NotificationKinds.TripStarted, Beginning.Of(envelope, envelope.Data.RiderId, envelope.Data.TripId), cancellationToken);

    public Task HandleAsync(EventEnvelope<TripEnded> envelope, CancellationToken cancellationToken) =>
        start.BeginAsync(
            NotificationKinds.TripEnded,
            Beginning.Of(
                envelope,
                envelope.Data.RiderId,
                envelope.Data.TripId,
                (NotificationKinds.Amount, TextForms.Amount(envelope.Data.FinalFare))),
            cancellationToken);

    public Task HandleAsync(EventEnvelope<TripCompleted> envelope, CancellationToken cancellationToken) =>
        start.BeginAsync(
            NotificationKinds.TripCompleted, Beginning.Of(envelope, envelope.Data.RiderId, envelope.Data.TripId), cancellationToken);

    public Task HandleAsync(EventEnvelope<TripNoDriverFound> envelope, CancellationToken cancellationToken) =>
        start.BeginAsync(
            NotificationKinds.NoDriverFound, Beginning.Of(envelope, envelope.Data.RiderId, envelope.Data.TripId), cancellationToken);

    public Task HandleAsync(EventEnvelope<TripReturnedToSearch> envelope, CancellationToken cancellationToken) =>
        start.BeginAsync(
            NotificationKinds.SearchingAgain, Beginning.Of(envelope, envelope.Data.RiderId, envelope.Data.TripId), cancellationToken);

    public async Task HandleAsync(EventEnvelope<TripCancelled> envelope, CancellationToken cancellationToken)
    {
        var (trip, rider, by, reason) = (envelope.Data.TripId, envelope.Data.RiderId, envelope.Data.CancelledBy.Kind, envelope.Data.Reason);
        if (by is TripActorKind.Staff or TripActorKind.System)
        {
            await start.BeginAsync(
                NotificationKinds.CancelledForRider,
                Beginning.Of(envelope, rider, trip, (NotificationKinds.Reason, CancellationReasons.ToldTo(TripActorKind.Rider, reason))),
                cancellationToken);
        }

        if (envelope.Data.DriverId is { } driver && by != TripActorKind.Driver)
        {
            await start.BeginAsync(
                NotificationKinds.CancelledForDriver,
                Beginning.Of(envelope, driver, trip, (NotificationKinds.Reason, CancellationReasons.ToldTo(TripActorKind.Driver, reason))),
                cancellationToken);
        }
    }
}

/// <summary>An offer has its card on the channel. Here begins its push alone, which goes when nobody reads the card in time.</summary>
internal sealed class OfferNotifications(NotificationStart start) : IHandles<OfferSent>
{
    public Task HandleAsync(EventEnvelope<OfferSent> envelope, CancellationToken cancellationToken) => start.BeginAsync(
        NotificationKinds.OfferNew,
        new()
        {
            AccountId = envelope.Data.DriverId,
            EventId = envelope.EventId,
            OccurredAt = envelope.OccurredAt,
            Offer = (envelope.Data.OfferId, envelope.Data.Deadline),
            Values = Beginning.Known(
                (NotificationKinds.MinutesLeft, envelope.Data.ArrivalSeconds is { } seconds ? TextForms.Arrival(seconds) : null)),
        },
        cancellationToken);
}

/// <summary>A driver who is online fell silent. His app hears nothing, so his push goes at once (F-06 BR-6).</summary>
internal sealed class SilenceNotifications(NotificationStart start) : IHandles<DriverPresenceEnded>
{
    public Task HandleAsync(EventEnvelope<DriverPresenceEnded> envelope, CancellationToken cancellationToken) => start.BeginAsync(
        NotificationKinds.DriverOffline, Beginning.Of(envelope, envelope.Data.DriverId, tripId: null), cancellationToken);
}
