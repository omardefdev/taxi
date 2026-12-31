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

    /// <summary>F-17 BR-6: the own roles and the own access are the business of somebody else.</summary>
    public static readonly ErrorCode OwnAccount = new(
        "identity.own_account",
        403,
        new("هذا حسابك أنت", "This is your own account"),
        new("لا أحد يغيّر أدواره أو يوقف دخوله بنفسه. اطلب ذلك من مدير آخر.", "Nobody changes the own roles or ends the own access. Ask another administrator."));

    public static readonly ErrorCode StaffExists = new(
        "identity.staff_exists",
        409,
        new("اسم المستخدم محجوز", "The user name is taken"),
        new("يوجد حساب موظف بهذا الاسم. اختر اسماً آخر.", "A staff account with this user name exists already. Choose another one."));

    public static readonly ErrorCode RoleExists = new(
        "identity.role_exists",
        409,
        new("الدور موجود", "The role exists"),
        new("يوجد دور بهذا الاسم. اختر اسماً آخر.", "A role with this name exists already. Choose another one."));

    public static readonly ErrorCode RoleInUse = new(
        "identity.role_in_use",
        409,
        new("الدور مستخدم", "The role is in use"),
        new("يحمل موظف واحد على الأقل هذا الدور. انزعه عن الموظفين أولاً.", "At least one staff member holds this role. Take it from them first."));

    public static readonly ErrorCode RoleFixed = new(
        "identity.role_fixed",
        409,
        new("هذا الدور لا يتغير", "This role does not change"),
        new("يملك مدير النظام كل الصلاحيات دائماً.", "The system administrator always holds every permission."));

    public static readonly ErrorCode RoleReadOnly = new(
        "identity.role_read_only",
        409,
        new("هذا الدور للاطلاع فقط", "This role only reads"),
        new("لا يأخذ المدقق إلا صلاحيات العرض والتصدير.", "An auditor takes only permissions to view and to export."));

    public static readonly ErrorCode LastAdministrator = new(
        "identity.last_administrator",
        409,
        new("آخر مدير للنظام", "The last administrator"),
        new("لا يوجد مدير نظام آخر يستطيع الدخول. أضف مديراً آخر أولاً.", "No other system administrator can sign in. Add another one first."));

    public static readonly ErrorCode SetupNotNeeded = new(
        "identity.setup_not_needed",
        409,
        new("الإعداد مكتمل", "The setup is complete"),
        new("للحساب كلمة مرور وتحقق بخطوتين. أعد تعيين أحدهما أولاً.", "The account has a password and a second step. Reset one of them first."));

    public static readonly ErrorCode CodeExpired = new(
        "identity.code_expired",
        409,
        new("انتهت صلاحية الرمز", "The code has ended"),
        new("اطلب رمزاً جديداً.", "Ask for a new code."));

    public static readonly ErrorCode OpenTripExists = new(
        "identity.open_trip_exists",
        409,
        new("لديك رحلة مفتوحة", "You have an open trip"),
        new("لا يمكن حذف الحساب قبل انتهاء الرحلة.", "The account can be deleted after the trip has ended."));

    /// <summary>F-03 BR-8: a rider has one home and one work at most.</summary>
    public static readonly ErrorCode AddressTypeTaken = new(
        "identity.address_type_taken",
        409,
        new("لديك عنوان من هذا النوع", "You have an address of this type"),
        new("يُحفظ منزل واحد وعمل واحد. عدّل العنوان الموجود أو اختر نوعاً آخر.", "One home and one work can be saved. Change the address that you have, or choose another type."));

    /// <summary>F-03 BR-10. <see cref="AddressLimitOf"/> says the limit too.</summary>
    public static readonly ErrorCode AddressLimitReached = new(
        "identity.address_limit_reached",
        409,
        new("لا يمكن حفظ عنوان آخر", "No other address can be saved"),
        new("احذف عنواناً محفوظاً ثم أعد المحاولة.", "Delete a saved address, then try again."));

    /// <summary>The answer also has the number of the attempts that are left.</summary>
    public static readonly ErrorCode CodeWrong = new(
        "identity.code_wrong",
        422,
        new("الرمز غير صحيح", "The code is wrong"),
        new("تحقق من الرمز في الرسالة وأعد المحاولة.", "Look at the code in the message and try again."));

    /// <summary>The refusal at the limit of the saved addresses. It names the limit, because no app receives the setting.</summary>
    public static AppException AddressLimitOf(int most) => new(new ErrorCode(
        AddressLimitReached.Code,
        AddressLimitReached.Status,
        AddressLimitReached.Title,
        new(
            $"الحد الأعلى للعناوين المحفوظة هو {most}. {AddressLimitReached.Detail.Arabic}",
            $"The limit of saved addresses is {most}. {AddressLimitReached.Detail.English}")));
}
