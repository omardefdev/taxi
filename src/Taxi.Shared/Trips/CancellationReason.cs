using System.Collections.Frozen;
using System.Text.Json.Serialization;
using Taxi.Shared.Errors;

namespace Taxi.Shared.Trips;

/// <summary>
/// Why a trip was cancelled or given back: the fourteen codes of docs/spec/05-trip-lifecycle.md section 3
/// (<c>Q-03</c>). In JSON and in the database a reason is its code.
/// </summary>
public enum CancellationReason
{
    [JsonStringEnumMemberName("rider_changed_mind")]
    RiderChangedMind,

    [JsonStringEnumMemberName("rider_driver_late")]
    RiderDriverLate,

    [JsonStringEnumMemberName("rider_wrong_address")]
    RiderWrongAddress,

    [JsonStringEnumMemberName("rider_driver_asked")]
    RiderDriverAsked,

    [JsonStringEnumMemberName("rider_other")]
    RiderOther,

    [JsonStringEnumMemberName("driver_vehicle_problem")]
    DriverVehicleProblem,

    [JsonStringEnumMemberName("driver_cannot_reach")]
    DriverCannotReach,

    [JsonStringEnumMemberName("driver_emergency")]
    DriverEmergency,

    [JsonStringEnumMemberName("driver_other")]
    DriverOther,

    [JsonStringEnumMemberName("admin_rider_no_show")]
    AdminRiderNoShow,

    [JsonStringEnumMemberName("admin_rider_request")]
    AdminRiderRequest,

    [JsonStringEnumMemberName("admin_safety")]
    AdminSafety,

    [JsonStringEnumMemberName("admin_duplicate")]
    AdminDuplicate,

    [JsonStringEnumMemberName("admin_other")]
    AdminOther,
}

/// <summary>What is known of each reason: its code, its names, who may give it, and what the others read.</summary>
public static class CancellationReasons
{
    private static readonly LocalizedText Another = new("سبب آخر", "Another reason");

    private static readonly FrozenDictionary<CancellationReason, Facts> Known = new Dictionary<CancellationReason, Facts>
    {
        [CancellationReason.RiderChangedMind] = new("rider_changed_mind", TripActorKind.Rider, new("غيّرت رأيي", "I changed my mind"))
        {
            ForDriver = new("غيّر الزبون رأيه", "The rider changed their mind"),
        },
        [CancellationReason.RiderDriverLate] = new("rider_driver_late", TripActorKind.Rider, new("تأخر السائق", "The driver is late"))
        {
            ForDriver = new("قال الزبون إنك تأخرت", "The rider said that you were late"),
        },
        [CancellationReason.RiderWrongAddress] = new("rider_wrong_address", TripActorKind.Rider, new("العنوان غير صحيح", "The address is wrong"))
        {
            ForDriver = new("أدخل الزبون عنواناً غير صحيح", "The rider entered a wrong address"),
        },
        [CancellationReason.RiderDriverAsked] = new("rider_driver_asked", TripActorKind.Rider, new("طلب السائق الإلغاء", "The driver asked me to cancel"))
        {
            ForDriver = new("قال الزبون إنك طلبت الإلغاء", "The rider said that you asked to cancel"),
        },
        [CancellationReason.RiderOther] = new("rider_other", TripActorKind.Rider, Another, NeedsText: true),
        [CancellationReason.DriverVehicleProblem] = new("driver_vehicle_problem", TripActorKind.Driver, new("عطل في المركبة", "Vehicle problem")),
        [CancellationReason.DriverCannotReach] = new("driver_cannot_reach", TripActorKind.Driver, new("تعذّر الوصول إلى نقطة الانطلاق", "Cannot reach the pickup point")),
        [CancellationReason.DriverEmergency] = new("driver_emergency", TripActorKind.Driver, new("ظرف طارئ", "Emergency")),
        [CancellationReason.DriverOther] = new("driver_other", TripActorKind.Driver, Another, NeedsText: true),
        [CancellationReason.AdminRiderNoShow] = new("admin_rider_no_show", TripActorKind.Staff, new("الزبون لم يحضر", "The rider did not show up"))
        {
            ForRider = new("لم تحضر إلى نقطة الانطلاق", "You did not come to the pickup point"),
            ForDriver = new("لم يحضر الزبون", "The rider did not show up"),
        },
        [CancellationReason.AdminRiderRequest] = new("admin_rider_request", TripActorKind.Staff, new("بطلب من الزبون", "At the rider's request"))
        {
            ForRider = new("بطلب منك", "At your request"),
            ForDriver = new("بطلب من الزبون", "At the rider's request"),
        },
        [CancellationReason.AdminSafety] = new("admin_safety", TripActorKind.Staff, new("سبب يتعلق بالسلامة", "Safety"))
        {
            ForRider = new("سبب يتعلق بالسلامة", "Safety"),
            ForDriver = new("سبب يتعلق بالسلامة", "Safety"),
        },
        [CancellationReason.AdminDuplicate] = new("admin_duplicate", TripActorKind.Staff, new("طلب مكرر", "Duplicate request"))
        {
            ForRider = new("طلب مكرر", "Duplicate request"),
            ForDriver = new("طلب مكرر", "Duplicate request"),
        },
        [CancellationReason.AdminOther] = new("admin_other", TripActorKind.Staff, Another, NeedsText: true),
    }.ToFrozenDictionary();

    private static readonly FrozenDictionary<string, CancellationReason> ByCode =
        Known.ToFrozenDictionary(pair => pair.Value.Code, pair => pair.Key, StringComparer.Ordinal);

    /// <summary>For example <c>rider_changed_mind</c>.</summary>
    public static string CodeOf(CancellationReason reason) => Known[reason].Code;

    /// <summary>The reason of a code that <see cref="CodeOf"/> gave.</summary>
    public static CancellationReason Parse(string code) =>
        ByCode.TryGetValue(code, out var reason) ? reason : throw new FormatException($"'{code}' is not the code of a reason.");

    /// <summary>What a person reads.</summary>
    public static LocalizedText NameOf(CancellationReason reason) => Known[reason].Name;

    /// <summary>
    /// What a rider or a driver reads when somebody else cancelled his trip. Null for "another reason", which says
    /// nothing, and for a reason that never reaches this reader.
    /// </summary>
    public static LocalizedText? ToldTo(TripActorKind reader, CancellationReason reason) => reader switch
    {
        TripActorKind.Rider => Known[reason].ForRider,
        TripActorKind.Driver => Known[reason].ForDriver,
        _ => null,
    };

    /// <summary>Whether a rider, a driver or a staff member gives this reason.</summary>
    public static TripActorKind ActorOf(CancellationReason reason) => Known[reason].Actor;

    /// <summary>"Another reason" says nothing by itself, so it comes with a short text.</summary>
    public static bool NeedsText(CancellationReason reason) => Known[reason].NeedsText;

    /// <summary>The reasons of one kind of actor, in the order in which a screen shows them.</summary>
    public static IReadOnlyList<CancellationReason> Of(TripActorKind actor) =>
        [.. Enum.GetValues<CancellationReason>().Where(reason => ActorOf(reason) == actor)];

    private sealed record Facts(string Code, TripActorKind Actor, LocalizedText Name, bool NeedsText = false)
    {
        /// <summary>The reason in the words for the rider, when somebody else gave it.</summary>
        public LocalizedText? ForRider { get; init; }

        /// <summary>The reason in the words for the driver, when somebody else gave it.</summary>
        public LocalizedText? ForDriver { get; init; }
    }
}
