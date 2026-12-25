using Taxi.Shared.Errors;

namespace Taxi.Modules.Catalog.Application;

/// <summary>The codes of this module. A test compares them with docs/spec/02-conventions.md section 5.</summary>
internal static class CatalogErrors
{
    public static readonly ErrorCode PlaceLimitReached = new(
        "catalog.place_limit_reached",
        409,
        new("جدول الأماكن ممتلئ", "The places table is full"),
        new("لا يتسع الجدول لمكان آخر. احذف مكاناً لم يعد لازماً.", "The table takes no more places. Remove one that is no longer needed."));

    public static readonly ErrorCode NameTaken = new(
        "catalog.name_taken",
        409,
        new("الاسم مستخدم", "The name is taken"),
        new("يوجد سجل آخر من النوع نفسه بهذا الاسم. اختر اسماً آخر.", "Another record of the same kind has this name. Choose another one."));

    public static readonly ErrorCode PlateTaken = new(
        "catalog.plate_taken",
        409,
        new("رقم اللوحة مستخدم", "The plate is taken"),
        new("توجد مركبة مفعّلة بهذه اللوحة. أوقف تلك المركبة أولاً أو صحّح الرقم.", "An active vehicle has this plate. Switch that vehicle off first, or correct the plate."));

    public static readonly ErrorCode CapacityAboveSeats = new(
        "catalog.capacity_above_seats",
        409,
        new("السعة أكبر من عدد المقاعد", "The capacity is above the seats"),
        new("لا يمكن أن تكون سعة نوع الخدمة أكبر من عدد مقاعد المركبة.", "A service type cannot take more passengers than its vehicles have seats."));

    public static readonly ErrorCode RecordInUse = new(
        "catalog.record_in_use",
        409,
        new("السجل مستخدم", "The record is in use"),
        new("لا يمكن حذف سجل يستخدمه النظام.", "A record that something uses cannot be deleted."));

    public static readonly ErrorCode ZoneLimitReached = new(
        "catalog.zone_limit_reached",
        409,
        new("عدد المناطق بلغ الحد الأقصى", "There are as many zones as possible"),
        new("لا يمكن إضافة منطقة أخرى. احذف منطقة لم تعد لازمة.", "No more zones can be added. Delete one that is no longer needed."));

    /// <summary>The exception holds the place in <see cref="AppException.At"/>.</summary>
    public static readonly ErrorCode ZoneBorderCrosses = new(
        "catalog.zone_border_crosses",
        422,
        new("حدود المنطقة تتقاطع", "The border crosses itself"),
        new("حدود المنطقة تتقاطع أو تتلامس مع نفسها. انقل النقاط القريبة من هذا الموضع.", "The border of the zone crosses or touches itself. Move the corners near that place."));

    public static readonly ErrorCode RouteNotFound = new(
        "catalog.route_not_found",
        422,
        new("لا يوجد طريق", "There is no road"),
        new("لا يوجد طريق يصل بين النقطتين. اختر نقطة أقرب إلى طريق.", "No road connects the points. Choose a point closer to a road."));
}
