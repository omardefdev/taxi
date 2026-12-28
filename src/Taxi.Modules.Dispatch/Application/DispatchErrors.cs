using Taxi.Shared.Errors;

namespace Taxi.Modules.Dispatch.Application;

/// <summary>The codes of this module. A test compares them with docs/spec/02-conventions.md section 5.</summary>
internal static class DispatchErrors
{
    /// <summary>It says the same to who lost and to who was late, and nothing of who won.</summary>
    public static readonly ErrorCode OfferNoLongerOpen = new(
        "dispatch.offer_no_longer_open",
        409,
        new("لم يعد العرض متاحاً", "The offer is no longer open"),
        new("انتهت مهلة العرض أو أخذ الرحلة سائق آخر. انتظر العرض التالي.", "The time for the offer is over, or another driver took the trip. Wait for the next offer."));

    /// <summary>The exception says in <see cref="AppException.Reason"/> which condition failed.</summary>
    public static readonly ErrorCode DriverNotAvailable = new(
        "dispatch.driver_not_available",
        409,
        new("السائق غير متاح", "The driver is not available"),
        new("لا يمكن عرض الرحلة على هذا السائق الآن. اختر سائقاً آخر.", "The trip cannot be offered to this driver now. Choose another one."));

    public static readonly ErrorCode TripNotSearching = new(
        "dispatch.trip_not_searching",
        409,
        new("الرحلة لا تبحث عن سائق", "The trip does not look for a driver"),
        new("أخذ سائق هذه الرحلة أو انتهى البحث عن سائق لها. حدّث الرحلة ثم تابع.", "A driver has this trip, or its search has ended. Refresh the trip, then go on."));
}
