namespace Taxi.Shared.Errors;

/// <summary>The codes that belong to no module. A test compares them with docs/spec/02-conventions.md section 5.</summary>
public static class CommonErrors
{
    public static readonly ErrorCode ValidationFailed = new(
        "common.validation_failed",
        400,
        new("بيانات الطلب غير صحيحة", "The request is not valid"),
        new("حقل واحد على الأقل ناقص أو غير صحيح.", "At least one field is missing or malformed."));

    public static readonly ErrorCode IdempotencyKeyRequired = new(
        "common.idempotency_key_required",
        400,
        new("مفتاح الطلب ناقص", "The request key is missing"),
        new("هذا الطلب يحتاج الترويسة Idempotency-Key.", "This request needs the header Idempotency-Key."));

    public static readonly ErrorCode FormExpired = new(
        "common.form_expired",
        400,
        new("انتهت صلاحية الصفحة", "The page is out of date"),
        new("لم يُنفَّذ الطلب. افتح الصفحة من جديد ثم أعد المحاولة.", "The request was not carried out. Open the page again, then repeat it."));

    public static readonly ErrorCode AppUpdateRequired = new(
        "common.app_update_required",
        403,
        new("يلزم تحديث التطبيق", "An update of the app is required"),
        new("هذا الإصدار من التطبيق لم يعد مدعوماً. حدّث التطبيق للمتابعة.", "This version of the app is no longer supported. Update the app to go on."));

    public static readonly ErrorCode FeatureDisabled = new(
        "common.feature_disabled",
        403,
        new("الميزة غير متاحة", "The feature is not available"),
        new("هذه الميزة متوقفة حالياً.", "This feature is switched off at the moment."));

    public static readonly ErrorCode PermissionDenied = new(
        "common.permission_denied",
        403,
        new("لا تملك الصلاحية", "You do not have the permission"),
        new("لا يسمح لك دورك بهذا الإجراء.", "Your role does not allow this action."));

    public static readonly ErrorCode NotFound = new(
        "common.not_found",
        404,
        new("غير موجود", "Not found"),
        new("لا يوجد شيء على هذا العنوان، أو أنه غير متاح لك.", "Nothing is at this address, or it is not available to you."));

    public static readonly ErrorCode MethodNotAllowed = new(
        "common.method_not_allowed",
        405,
        new("طريقة الطلب غير مدعومة", "The method is not supported"),
        new("هذا العنوان لا يقبل طريقة الطلب المستخدمة.", "This address does not accept the method of the request."));

    public static readonly ErrorCode VersionConflict = new(
        "common.version_conflict",
        409,
        new("تغيّر السجل", "The record has changed"),
        new("عدّل شخص آخر هذا السجل بعد أن قرأته. اقرأه من جديد ثم أعد المحاولة.", "Somebody changed this record after you read it. Read it again, then repeat the change."));

    public static readonly ErrorCode PayloadTooLarge = new(
        "common.payload_too_large",
        413,
        new("الطلب أكبر من المسموح", "The request is too large"),
        new("حجم محتوى الطلب يتجاوز الحد المسموح.", "The content of the request is larger than the limit."));

    public static readonly ErrorCode UnsupportedMediaType = new(
        "common.unsupported_media_type",
        415,
        new("نوع المحتوى غير مدعوم", "The type of the content is not supported"),
        new("أرسل محتوى الطلب بصيغة JSON.", "Send the content of the request as JSON."));

    public static readonly ErrorCode IdempotencyKeyReused = new(
        "common.idempotency_key_reused",
        422,
        new("مفتاح الطلب مستخدم", "The request key was used before"),
        new("استُخدم المفتاح نفسه مع محتوى مختلف.", "The same key came with another content."));

    public static readonly ErrorCode RateLimited = new(
        "common.rate_limited",
        429,
        new("طلبات كثيرة", "Too many requests"),
        new("أرسلت طلبات كثيرة خلال وقت قصير. انتظر قليلاً ثم أعد المحاولة.", "You sent too many requests in a short time. Wait a little, then try again."));

    public static readonly ErrorCode UnexpectedError = new(
        "common.unexpected_error",
        500,
        new("حدث خطأ غير متوقع", "Something went wrong"),
        new("تعذّر تنفيذ الطلب. إذا تكرر الخطأ فأرسل رقم التتبع إلى الدعم.", "The request could not be completed. If it happens again, send the trace number to the support."));

    public static readonly ErrorCode TemporarilyUnavailable = new(
        "common.temporarily_unavailable",
        503,
        new("الخدمة غير متاحة مؤقتاً", "The service is not available at the moment"),
        new("أعد المحاولة بعد قليل.", "Try again in a moment."));
}
