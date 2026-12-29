using Taxi.Shared.Errors;

namespace Taxi.Modules.Trips.Domain;

/// <summary>
/// The codes of this module. The machine refuses with them, so they stand in the domain. A test compares them
/// with docs/spec/02-conventions.md section 5.
/// </summary>
internal static class TripErrors
{
    public static readonly ErrorCode InvalidTransition = new(
        "trips.invalid_transition",
        409,
        new("لا يمكن تنفيذ هذا الإجراء الآن", "This is not possible now"),
        new("تغيّرت حالة الرحلة أو لا تسمح بهذا الإجراء. حدّث الرحلة ثم تابع.", "The state of the trip has changed or does not allow this. Refresh the trip, then go on."));

    public static readonly ErrorCode ActiveTripExists = new(
        "trips.active_trip_exists",
        409,
        new("لديك رحلة مفتوحة", "You have an open trip"),
        new("أكمل رحلتك الحالية أو ألغها قبل أن تطلب رحلة أخرى.", "Finish or cancel your current trip before you request another one."));

    /// <summary>The exception holds the metres in <see cref="AppException.DistanceMetres"/> when a place is known.</summary>
    public static readonly ErrorCode NotAtPickup = new(
        "trips.not_at_pickup",
        409,
        new("لم تصل إلى نقطة الانطلاق بعد", "You are not at the pickup point yet"),
        new("اقترب من نقطة الانطلاق وتأكد من تشغيل تحديد الموقع ثم أعد المحاولة.", "Go closer to the pickup point, check that the location is on, then try again."));

    public static readonly ErrorCode EstimateUsed = new(
        "trips.estimate_used",
        409,
        new("السعر التقديري مستخدم", "The estimate was used"),
        new("بدأت رحلة بهذا السعر التقديري من قبل. اطلب سعراً تقديرياً جديداً.", "A trip was started with this estimate already. Ask for a new estimate."));

    /// <summary>The exception holds the time that is left in <see cref="AppException.RetryAfter"/>.</summary>
    public static readonly ErrorCode NoShowTooEarly = new(
        "trips.no_show_too_early",
        409,
        new("لم تنته مدة الانتظار", "The waiting time is not over"),
        new("انتظر الزبون عند نقطة الانطلاق حتى تنتهي مدة الانتظار ثم أبلغ عن عدم حضوره.", "Wait for the rider at the pickup point until the waiting time is over, then report it."));

    /// <summary>The exception holds the attempts that are left in <see cref="AppException.AttemptsLeft"/>.</summary>
    public static readonly ErrorCode CodeWrong = new(
        "trips.code_wrong",
        422,
        new("رمز الرحلة غير صحيح", "The trip code is wrong"),
        new("اطلب من الزبون الرمز الظاهر في تطبيقه ثم أدخله من جديد.", "Ask the rider for the code in the rider app, then enter it again."));

    /// <summary>What was typed can be no code of the trip. It takes no attempt.</summary>
    public static FieldError NotACodeOf(int length) => new(
        "malformed",
        new($"الرمز {length} أرقام.", $"The code has {length} digits."));

    public static readonly ErrorCode CodeLocked = new(
        "trips.code_locked",
        409,
        new("رمز الرحلة مقفل", "The trip code is locked"),
        new("اتصل بالإدارة لتصدر رمزاً جديداً، ثم اطلبه من الزبون.", "Call the company for a new code, then ask the rider for it."));

    public static readonly ErrorCode AlreadyRated = new(
        "trips.already_rated",
        409,
        new("قيّمت هذه الرحلة من قبل", "You have rated this trip"),
        new("لكل رحلة تقييم واحد، ولا يمكن تغييره.", "A trip has one rating, and it cannot be changed."));

    /// <summary>A rating names each criterion once.</summary>
    public static readonly FieldError CriterionTwice = new(
        "malformed", new("لكل معيار علامة واحدة.", "Each criterion has one mark."));

    public static readonly ErrorCode RatingClosed = new(
        "trips.rating_closed",
        409,
        new("انتهت مدة التقييم", "The time for a rating is over"),
        new("لم يعد تقييم هذه الرحلة ممكناً.", "This trip can no longer be rated."));
}
