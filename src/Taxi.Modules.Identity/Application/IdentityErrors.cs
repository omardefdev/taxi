using Taxi.Shared.Errors;

namespace Taxi.Modules.Identity.Application;

/// <summary>The codes of this module. A test compares them with docs/spec/02-conventions.md section 5.</summary>
internal static class IdentityErrors
{
    public static readonly ErrorCode SessionExpired = new(
        "identity.session_expired",
        401,
        new("انتهت الجلسة", "The session has ended"),
        new("سجّل الدخول من جديد للمتابعة.", "Sign in again to go on."));

    public static readonly ErrorCode ConsentRequired = new(
        "identity.consent_required",
        403,
        new("التسجيل غير مكتمل", "The registration is not finished"),
        new("أكمل التسجيل ووافق على الشروط الحالية للمتابعة.", "Finish the registration and accept the current terms to go on."));

    public static readonly ErrorCode AccountBlocked = new(
        "identity.account_blocked",
        403,
        new("الحساب موقوف", "The account is blocked"),
        new("لا يمكن الدخول بهذا الحساب. تواصل مع الشركة.", "This account cannot sign in. Contact the company."));

    public static readonly ErrorCode DriverNotRegistered = new(
        "identity.driver_not_registered",
        403,
        new("الرقم غير مسجّل", "The number is not registered"),
        new("لا يوجد حساب سائق بهذا الرقم. تواصل مع الشركة.", "No driver account has this number. Contact the company."));

    public static readonly ErrorCode DriverExists = new(
        "identity.driver_exists",
        409,
        new("السائق موجود", "The driver exists"),
        new("يوجد حساب سائق بهذا الرقم.", "A driver account with this number exists already."));

    public static readonly ErrorCode CodeExpired = new(
        "identity.code_expired",
        409,
        new("انتهت صلاحية الرمز", "The code has ended"),
        new("اطلب رمزاً جديداً.", "Ask for a new code."));

    /// <summary>The answer also has the number of the attempts that are left.</summary>
    public static readonly ErrorCode CodeWrong = new(
        "identity.code_wrong",
        422,
        new("الرمز غير صحيح", "The code is wrong"),
        new("تحقق من الرمز في الرسالة وأعد المحاولة.", "Look at the code in the message and try again."));
}
