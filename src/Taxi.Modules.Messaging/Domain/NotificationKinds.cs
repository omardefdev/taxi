using System.Collections.Frozen;
using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;
using Taxi.Shared.Messaging;

namespace Taxi.Modules.Messaging.Domain;

/// <summary>
/// Every kind that the code knows, in the order of docs/spec/07-notifications.md. The handlers, the texts, the
/// page, the setting with the kinds for SMS and the test against the specification read this one place.
/// </summary>
internal static class NotificationKinds
{
    public const string DriverName = "driverName";
    public const string MinutesLeft = "minutes";
    public const string Amount = "amount";
    public const string Reason = "reason";
    public const string TripNumber = "tripNumber";
    public const string Code = "code";
    public const string Plate = "plate";

    /// <summary>
    /// The longest first name that stands in a text (PLAN-20 section 3.4). One with more signs is left out, so that no
    /// text needs a third SMS.
    /// </summary>
    public const int LongestName = 30;

    private static readonly TextValue FirstNameOfDriver = new(
        DriverName,
        CanBeMissing: true,
        NamesPerson: true,
        new("أحمد", "Ahmad"),
        // A name in Arabic letters makes an English text as long as an Arabic one.
        TextForms.Same(new string('س', LongestName)));

    private static readonly TextValue Minutes = new(
        MinutesLeft, CanBeMissing: true, NamesPerson: false, TextForms.Minutes(5), TextForms.Minutes(1111));

    private static readonly TextValue Why = new(
        Reason,
        CanBeMissing: true,
        NamesPerson: false,
        new("طلب مكرر", "Duplicate request"),
        // Longer than the words of every reason. A test compares them.
        new(new string('س', 40), new string('m', 50)));

    public static NotificationKind VerificationCode { get; } = new()
    {
        Key = SmsKinds.VerificationCode,
        Reader = NotificationReader.NumberOwner,
        Ways = NotificationWays.Sms,
        IsListed = false,
        Event = new("طلب شخص رمز التحقق", "Somebody asked for a verification code"),
        Default = new(
            "رمز التحقق: {code}. صالح لمدة {minutes}. لا تشاركه مع أحد.",
            "Verification code: {code}. Valid for {minutes}. Do not share it."),
        Values =
        [
            new(Code, CanBeMissing: false, NamesPerson: false, TextForms.Same("123456"), TextForms.Same("12345678")),
            new(MinutesLeft, CanBeMissing: false, NamesPerson: false, TextForms.Minutes(5), TextForms.Minutes(60)),
        ],
    };

    /// <summary>A kind of its own, so that the text says what the code does.</summary>
    public static NotificationKind AccountDeletionCode { get; } = new()
    {
        Key = SmsKinds.AccountDeletionCode,
        Reader = NotificationReader.NumberOwner,
        Ways = NotificationWays.Sms,
        IsListed = false,
        Event = new("طلب شخص رمز حذف الحساب", "Somebody asked for a code to delete an account"),
        Default = new(
            "رمز حذف حسابك: {code}. صالح لمدة {minutes}. لا تشاركه مع أحد.",
            "Code to delete your account: {code}. Valid for {minutes}. Do not share it."),
        Values = VerificationCode.Values,
    };

    /// <summary>
    /// The code goes to the number of the rider alone. It stands in no list and in no push, because the app reads it in the
    /// trip.
    /// </summary>
    public static NotificationKind TripCode { get; } = new()
    {
        Key = SmsKinds.TripCode,
        Reader = NotificationReader.Rider,
        Ways = NotificationWays.Sms,
        IsListed = false,
        Event = new("قبِل سائق الرحلة، أو أصدرت الإدارة رمزاً جديداً", "A driver accepted the trip, or staff issued a new code"),
        Default = new(
            "رمز رحلتك {code}. أعطه للسائق[ {driverName}] عند الركوب.[ المركبة {plate}.]",
            "Your trip code: {code}. Give it to the driver[ {driverName}] at pickup.[ Vehicle {plate}.]"),
        Values =
        [
            new(Code, CanBeMissing: false, NamesPerson: false, TextForms.Same("1234"), TextForms.Same("123456")),
            FirstNameOfDriver,
            new(
                Plate,
                CanBeMissing: true,
                NamesPerson: false,
                TextForms.Same("123456"),
                TextForms.Same(new string('س', VehicleForm.LongestPlate))),
        ],
    };

    public static NotificationKind TripAccepted { get; } = new()
    {
        Key = "ntf.trip_accepted_rider",
        Reader = NotificationReader.Rider,
        Ways = NotificationWays.Channel | NotificationWays.Push,
        IsListed = true,
        Event = new("قبِل سائق الرحلة", "A driver accepted the trip"),
        Default = new(
            "قبِل السائق[ {driverName}] رحلتك[، ويصل خلال {minutes}].",
            "Your driver[ {driverName}] accepted your trip[ and arrives in {minutes}]."),
        Values = [FirstNameOfDriver, Minutes],
    };

    public static NotificationKind DriverArrived { get; } = OfTrip(
        "ntf.driver_arrived_rider",
        new("وصل السائق إلى نقطة الانطلاق", "The driver arrived at the pickup point"),
        new("وصل السائق إلى نقطة الانطلاق.", "Your driver is at the pickup point."));

    public static NotificationKind TripStarted { get; } = OfTrip(
        "ntf.trip_started_rider",
        new("بدأت الرحلة", "The trip started"),
        new("بدأت الرحلة.", "Your trip has started."),
        ways: NotificationWays.Channel);

    public static NotificationKind TripEnded { get; } = OfTrip(
        "ntf.trip_ended_rider",
        new("انتهت الرحلة", "The trip ended"),
        new("انتهت الرحلة. الأجرة النهائية {amount}.", "Your trip has ended. Final fare {amount}."),
        values:
        [
            new(Amount, CanBeMissing: false, NamesPerson: false, TextForms.Same("25000 SYP"), TextForms.Same("9999999999999999.99 SYP")),
        ]);

    public static NotificationKind TripCompleted { get; } = OfTrip(
        "ntf.trip_completed_rider",
        new("تأكد دفع الرحلة", "The payment of the trip was confirmed"),
        new("تم الدفع وصدرت الفاتورة. قيّم السائق.", "Payment received and the invoice is ready. Rate your driver."));

    public static NotificationKind NoDriverFound { get; } = OfTrip(
        "ntf.trip_no_driver_rider",
        new("انتهى البحث بلا سائق", "The search ended without a driver"),
        new("لا يوجد سائق متاح الآن. يمكنك إعادة الطلب.", "No driver is available now. You can request again."));

    public static NotificationKind SearchingAgain { get; } = OfTrip(
        "ntf.trip_searching_again_rider",
        new("ترك السائق الرحلة، وعاد البحث عن سائق", "The driver gave the trip back, and the search goes on"),
        new("ألغى السائق الرحلة، ونبحث عن سائق آخر.", "The driver cancelled. We are looking for another driver."));

    public static NotificationKind CancelledForRider { get; } = OfTrip(
        "ntf.trip_cancelled_rider",
        new("ألغت الإدارة الرحلة", "The administration cancelled the trip"),
        new("ألغت الإدارة رحلتك.[ السبب: {reason}.]", "The company cancelled your trip.[ Reason: {reason}.]"),
        values: [Why]);

    public static NotificationKind CancelledForDriver { get; } = OfTrip(
        "ntf.trip_cancelled_driver",
        new("ألغى الزبون أو الإدارة رحلة لها سائق", "The rider or the administration cancelled a trip that had a driver"),
        new("أُلغيت الرحلة.[ السبب: {reason}.]", "The trip was cancelled.[ Reason: {reason}.]"),
        NotificationReader.Driver,
        values: [Why]);

    /// <summary>Its card is <c>OfferCreated</c> on the channel. So it stands in no list and never becomes an SMS (PLAN-19 section 3.7).</summary>
    public static NotificationKind OfferNew { get; } = new()
    {
        Key = "ntf.offer_new_driver",
        Reader = NotificationReader.Driver,
        Ways = NotificationWays.Channel | NotificationWays.Push,
        IsListed = false,
        Event = new("عُرضت رحلة على السائق", "A trip was offered to the driver"),
        Default = new("رحلة جديدة[ على بعد {minutes}].", "New trip[, {minutes} away]."),
        Values = [Minutes],
    };

    public static NotificationKind DriverOffline { get; } = OfTrip(
        "ntf.driver_offline_driver",
        new("انقطع اتصال سائق متصل", "The presence of an online driver ended"),
        new("انقطع اتصالك ولن تصلك عروض. افتح التطبيق.", "You are disconnected and get no offers. Open the app."),
        NotificationReader.Driver,
        NotificationWays.Push);

    public static NotificationKind TripNeedsAttention { get; } = new()
    {
        Key = "ntf.trip_needs_attention_staff",
        Reader = NotificationReader.DispatchStaff,
        Ways = NotificationWays.Channel,
        IsListed = false,
        Event = new("رحلة تنتظر إسناداً يدوياً، أو لها بلاغ عدم حضور، أو انقطع موقع سائقها، أو لم يُؤكَّد دفعها، أو قُفل رمزها",
            "A trip waits for a manual assignment, or has a no-show report, a lost signal, a late payment or a locked code"),
        Default = new("الرحلة[ {tripNumber}] تحتاج إلى متابعة: {reason}.", "Trip[ {tripNumber}] needs attention: {reason}."),
        Values =
        [
            new(TripNumber, CanBeMissing: true, NamesPerson: false, TextForms.Same("1024"), TextForms.Same("9223372036854775807")),
            Why with { CanBeMissing = false, Example = new("الدفع غير مؤكد", "the payment is not confirmed") },
        ],
    };

    public static IReadOnlyList<NotificationKind> All { get; } =
    [
        VerificationCode, AccountDeletionCode, TripCode, TripAccepted, DriverArrived, TripStarted, TripEnded, TripCompleted, NoDriverFound,
        SearchingAgain, CancelledForRider, CancelledForDriver, OfferNew, DriverOffline, TripNeedsAttention,
    ];

    private static readonly FrozenDictionary<string, NotificationKind> ByKey =
        All.ToFrozenDictionary(kind => kind.Key, StringComparer.Ordinal);

    /// <summary>The kind of a key, or null for one that the code does not know.</summary>
    public static NotificationKind? Find(string key) => ByKey.GetValueOrDefault(key);

    private static NotificationKind OfTrip(
        string key,
        LocalizedText begins,
        LocalizedText text,
        NotificationReader reader = NotificationReader.Rider,
        NotificationWays ways = NotificationWays.Channel | NotificationWays.Push,
        IReadOnlyList<TextValue>? values = null) => new()
        {
            Key = key,
            Reader = reader,
            Ways = ways,
            IsListed = true,
            Event = begins,
            Default = text,
            Values = values ?? [],
        };
}
