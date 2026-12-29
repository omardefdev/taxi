using Taxi.Modules.Messaging.Domain;
using Taxi.Shared.Dispatch;
using Taxi.Shared.Events;
using Taxi.Shared.Messaging;
using Taxi.Shared.Realtime;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Messaging.Application.Notifications;

/// <summary>
/// Tells the staff who assign trips that a trip needs one of them (PLAN-19 section 3.13). Nothing of it is kept but the
/// message on its way.
/// </summary>
internal sealed class StaffAlerts(NotificationTexts texts, Questions questions, ITripNumbers numbers, IRealtimeSender channel)
    : IHandles<TripAttentionNeeded>, IHandles<TripAssignmentNeeded>
{
    public Task HandleAsync(EventEnvelope<TripAttentionNeeded> envelope, CancellationToken cancellationToken) =>
        TellAsync(envelope.EventId, envelope.Data.TripId, AlertWords.Of(envelope.Data.Reason), cancellationToken);

    public Task HandleAsync(EventEnvelope<TripAssignmentNeeded> envelope, CancellationToken cancellationToken) =>
        TellAsync(envelope.EventId, envelope.Data.TripId, TripAlertReason.AssignmentNeeded, cancellationToken);

    private async Task TellAsync(Guid eventId, Guid trip, TripAlertReason reason, CancellationToken cancellationToken)
    {
        var number = (await questions.AskAsync(
            "the number of the trip", async ending => (object?)await numbers.FindAsync(trip, ending), cancellationToken)).Value as long?;
        var text = (await texts.ReadAsync(NotificationKinds.TripNeedsAttention, cancellationToken)).Fill(Beginning.Known(
            (NotificationKinds.TripNumber, number is { } known ? TextForms.Number(known) : null),
            (NotificationKinds.Reason, AlertWords.Of(reason))));
        // Its event names it, so an alert that comes twice is known by a page.
        channel.SendWithChange(
            RealtimeReceiver.StaffWith(Permissions.Dispatch.TripAssign),
            RealtimeSubject.Record("alert", eventId, 1),
            new TripNeedsAttention(trip, number, reason, text));
    }
}
