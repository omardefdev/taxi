using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Audit;
using Taxi.Shared.Events;
using Taxi.Shared.Primitives;
using Taxi.Shared.Realtime;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Application;

/// <summary>
/// What the others hear of a step: the modules by an event, the apps by a message, and the audit log when staff
/// act (PLAN-16 sections 3.13 and 3.15). Everything is stored with the next save. Nothing here holds a place.
/// </summary>
internal sealed class TripNews(IEventPublisher events, IRealtimeSender channel, IAuditLog audit)
{
    public void Tell(Trip trip, TripAct act, TripEvent written, Actor? staff)
    {
        PublishEvent(trip, act, written);
        // A report changes no state, so the apps have nothing to show.
        if (written.FromState != written.ToState)
        {
            SendState(trip);
        }

        if (staff is not null)
        {
            Record(trip, written, staff);
        }
    }

    /// <summary>Nobody confirmed the payment of a trip. Only the other modules hear of it.</summary>
    public void TellLatePayment(Trip trip) => Publish(trip, new TripAttentionNeeded(trip.Id, TripAttention.PaymentNotConfirmed));

    /// <summary>The driver of a trip fell silent. Only the other modules hear of it.</summary>
    public void TellLostSignal(Trip trip) => Publish(trip, new TripAttentionNeeded(trip.Id, TripAttention.SignalLost));

    /// <summary>The code of a trip takes no attempt any more. Only the other modules hear of it.</summary>
    public void TellLockedCode(Trip trip) => Publish(trip, new TripAttentionNeeded(trip.Id, TripAttention.CodeLocked));

    /// <summary>A staff member read the code of a trip. The entry says whether there was one, and never which.</summary>
    public void RecordOpenedCode(Trip trip, OpenCode? code, Actor staff) =>
        RecordCode(trip, "opened", staff, AuditChange.Of("readable", null, Say(code?.Digits is not null)));

    /// <summary>
    /// A staff member issued a new code. Both apps read the trip again: its version grew, so the message is newer than
    /// everything that they heard of the trip.
    /// </summary>
    public void TellNewCode(Trip trip, bool wasLocked, Actor staff)
    {
        SendToParties(trip, new TripCodeRenewed());
        RecordCode(trip, "renewed", staff, AuditChange.Of("was_locked", null, Say(wasLocked)));
    }

    private void RecordCode(Trip trip, string verb, Actor staff, AuditChange change) =>
        audit.Record(staff, new($"trips.trip_code.{verb}", "trip", trip.Id.ToString(), [change]));

    private static string Say(bool isSo) => isSo ? "true" : "false";

    private void PublishEvent(Trip trip, TripAct act, TripEvent written)
    {
        switch (act)
        {
            case StartSearchAct:
                Publish(trip, new TripSearchStarted(trip.Id, trip.RiderId, trip.ServiceTypeId, trip.DispatchMode));
                break;
            case AcceptAct:
                Publish(trip, new TripAccepted(trip.Id, trip.RiderId, trip.DriverId!.Value, trip.VehicleId!.Value));
                break;
            case EndSearchAct:
                Publish(trip, new TripNoDriverFound(trip.Id, trip.RiderId));
                break;
            case ArriveAct:
                Publish(trip, new TripDriverArrived(trip.Id, trip.RiderId, trip.DriverId!.Value));
                break;
            case StartAct:
                Publish(trip, new TripStarted(trip.Id, trip.RiderId, trip.DriverId!.Value));
                break;
            case EndAct end:
                Publish(trip, new TripEnded(trip.Id, trip.RiderId, trip.DriverId!.Value, trip.MoneyOf(trip.FinalFare!.Value)));
                // Only staff hear of these. The parties read both amounts in the answer.
                foreach (var reason in trip.AttentionAfter(end))
                {
                    Publish(trip, new TripAttentionNeeded(trip.Id, reason));
                }

                break;
            case CompleteAct:
                Publish(trip, new TripCompleted(
                    trip.Id,
                    trip.RiderId,
                    trip.DriverId!.Value,
                    trip.PaymentMethod,
                    trip.MoneyOf(trip.FinalFare!.Value),
                    trip.MoneyOf(trip.ReceivedAmount!.Value),
                    trip.MoneyOf(trip.UncollectedAmount!.Value),
                    act.Actor));
                break;
            case CancelAct cancel:
                Publish(trip, new TripCancelled(trip.Id, trip.RiderId, trip.DriverId, act.Actor, cancel.Reason, written.FromState!.Value));
                break;
            case GiveBackAct giveBack:
                Publish(trip, new TripReturnedToSearch(trip.Id, trip.RiderId, written.DriverId!.Value, giveBack.Reason));
                break;
            case ReportNoShowAct:
                Publish(trip, new TripAttentionNeeded(trip.Id, TripAttention.RiderNoShow));
                break;
            default:
                throw new InvalidOperationException($"No event tells of {act.GetType().Name}.");
        }
    }

    private void Publish<T>(Trip trip, T data)
        where T : IDomainEvent => events.PublishChange(data, trip.Id.ToString(), trip);

    /// <summary>The parties that the trip has after the step. Who gave it back is no party any more.</summary>
    private void SendState(Trip trip) => SendToParties(trip, new TripStatusChanged(trip.State));

    private void SendToParties<T>(Trip trip, T data)
        where T : IRealtimeEvent
    {
        // The version that the trip gets with the save.
        var subject = RealtimeSubject.Trip(trip.Id, trip.RowVersion + 1);
        channel.SendWithChange(RealtimeReceiver.Rider(trip.RiderId), subject, data);
        if (trip.DriverId is { } driver)
        {
            channel.SendWithChange(RealtimeReceiver.Driver(driver), subject, data);
        }
    }

    private void Record(Trip trip, TripEvent written, Actor staff)
    {
        var changes = new List<AuditChange> { AuditChange.Of("state", written.FromState?.ToString(), written.ToState.ToString()) };
        if (written.Reason is { } reason)
        {
            changes.Add(AuditChange.Of("reason", null, CancellationReasons.CodeOf(reason)));
        }

        Add("reason_text", written.ReasonText);
        if (written.Step is TripStep.End or TripStep.Complete)
        {
            Add("final_fare", Write(trip.FinalFare));
        }

        if (written.Step is TripStep.Complete)
        {
            Add("received", Write(trip.ReceivedAmount));
            Add("uncollected", Write(trip.UncollectedAmount));
            Add("lower_amount_reason", written.LowerAmountReason);
        }

        var verb = written.Step switch
        {
            TripStep.Cancel => "cancelled",
            TripStep.End => "ended",
            TripStep.Complete => "completed",
            _ => throw new InvalidOperationException($"Staff do not take the step {written.Step}."),
        };
        audit.Record(staff, new($"trips.trip.{verb}", "trip", trip.Id.ToString(), changes));

        void Add(string field, string? value)
        {
            if (value is not null)
            {
                changes.Add(AuditChange.Of(field, null, value));
            }
        }

        string? Write(decimal? amount) => amount is { } known ? trip.MoneyOf(known).ToString() : null;
    }
}
