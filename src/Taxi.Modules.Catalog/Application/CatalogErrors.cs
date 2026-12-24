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

    public static readonly ErrorCode RouteNotFound = new(
        "catalog.route_not_found",
        422,
        new("لا يوجد طريق", "There is no road"),
        new("لا يوجد طريق يصل بين النقطتين. اختر نقطة أقرب إلى طريق.", "No road connects the points. Choose a point closer to a road."));
}
