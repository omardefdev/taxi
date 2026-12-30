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
        TripAlertReason.FareDifference => new("الأجرة النهائية بعيدة عن التقديرية", "the final fare is far from the estimated fare"),
        TripAlertReason.NoUsablePoints => new("لا نقاط موقع صالحة للرحلة", "it has no usable location points"),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "An alert has one of the seven reasons."),
    };

    public static TripAlertReason Of(TripAttention attention) => attention switch
    {
        TripAttention.RiderNoShow => TripAlertReason.RiderNoShow,
        TripAttention.PaymentNotConfirmed => TripAlertReason.PaymentNotConfirmed,
        TripAttention.SignalLost => TripAlertReason.SignalLost,
        TripAttention.CodeLocked => TripAlertReason.CodeLocked,
        TripAttention.FareDifference => TripAlertReason.FareDifference,
        TripAttention.NoUsablePoints => TripAlertReason.NoUsablePoints,
        _ => throw new ArgumentOutOfRangeException(nameof(attention), attention, "A trip asks for attention for one of six reasons."),
    };
}
