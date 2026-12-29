using Taxi.Shared.Errors;
using Taxi.Shared.Messaging;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Messaging.Domain;

/// <summary>Why a trip needs somebody of the administration, in the words that stand in the alert.</summary>
internal static class AlertWords
{
    public static LocalizedText Of(TripAlertReason reason) => reason switch
    {
        TripAlertReason.AssignmentNeeded => new("بانتظار إسناد سائق", "it waits for a driver to be assigned"),
        TripAlertReason.RiderNoShow => new("أبلغ السائق أن الزبون لم يحضر", "the driver reported that the rider did not show up"),
        TripAlertReason.PaymentNotConfirmed => new("لم يؤكد السائق استلام النقد", "the driver did not confirm the cash"),
        TripAlertReason.SignalLost => new("انقطع موقع السائق", "the location of the driver is lost"),
        TripAlertReason.CodeLocked => new("رمز الرحلة مقفل ويلزم رمز جديد", "the trip code is locked and a new one is needed"),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "An alert has one of the five reasons."),
    };

    public static TripAlertReason Of(TripAttention attention) => attention switch
    {
        TripAttention.RiderNoShow => TripAlertReason.RiderNoShow,
        TripAttention.PaymentNotConfirmed => TripAlertReason.PaymentNotConfirmed,
        TripAttention.SignalLost => TripAlertReason.SignalLost,
        TripAttention.CodeLocked => TripAlertReason.CodeLocked,
        _ => throw new ArgumentOutOfRangeException(nameof(attention), attention, "A trip asks for attention for one of four reasons."),
    };
}
