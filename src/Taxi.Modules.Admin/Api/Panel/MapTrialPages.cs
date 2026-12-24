using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Taxi.Shared.Maps;
using Taxi.Shared.Panel;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Admin.Api.Panel;

/// <summary>
/// Everything that a map of the panel can do, with the values of the query, so that a developer sees it
/// before a real page needs it. What the query has wrong is left out. The permission is the one of the
/// first real page with a pick, the places of PLAN-14.
/// </summary>
[OnlyInDevelopment]
[NeedsPermission(Permissions.Catalog.PlaceManage)]
internal sealed class MapTrialPages : PanelPages
{
    public const string Address = PanelRoutes.Map + "/trial";
    public const string Latitude = "lat";
    public const string Longitude = "lng";

    /// <summary><c>place=33.5,36.3&amp;zoom=14&amp;marker=start,33.5,36.3,text&amp;line=…</c>, with any number of markers.</summary>
    [HttpGet(Address)]
    [ShowsMap]
    public IActionResult Show() => View("MapTrial", new MapTrial(new()
    {
        Place = PlaceIn(Query("place").Split(',')),
        Zoom = NumberIn(Query("zoom")) is { } zoom and >= ClientMap.SmallestZoom and <= ClientMap.LargestZoom ? zoom : null,
        Markers = [.. Request.Query["marker"].Select(MarkerIn).OfType<PanelMarker>()],
        Line = LineIn(Query("line")),
        Pick = Pick,
    }));

    /// <summary>Takes the form of the pick, as a page of PLAN-14 will, and shows what arrived.</summary>
    [HttpPost(Address)]
    [ShowsMap]
    public IActionResult Take()
    {
        var place = PlaceIn([Field(Latitude) ?? "", Field(Longitude) ?? ""]);
        return View("MapTrial", new MapTrial(new() { Place = place, Pick = Pick }, place));
    }

    private static PanelPick Pick => new(Latitude, Longitude);

    private string Query(string name) => Request.Query[name].ToString();

    private static PanelMarker? MarkerIn(string? text) =>
        text?.Split(',', 4) is [var kind, var lat, var lng, var words]
        && Enum.TryParse<PanelMarkerKind>(kind, ignoreCase: true, out var known) && Enum.IsDefined(known)
        && PlaceIn([lat, lng]) is { } place
            ? new(known, place, words)
            : null;

    private static GeoPoint? PlaceIn(string[] numbers) =>
        numbers is [var first, var second]
        && NumberIn(first) is { } lat && GeoPoint.IsLatitude(lat)
        && NumberIn(second) is { } lng && GeoPoint.IsLongitude(lng)
            ? new(lat, lng)
            : null;

    private static double? NumberIn(string text) =>
        double.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number)
            ? number
            : null;

    private static string? LineIn(string text)
    {
        try
        {
            return RouteLine.Read(text).Count > 1 ? text : null;
        }
        catch (FormatException)
        {
            return null;
        }
    }
}

/// <summary>What the trial page shows.</summary>
/// <param name="Map">The map with everything that the query asks for.</param>
/// <param name="Taken">The place that the form brought, or null before it was sent.</param>
internal sealed record MapTrial(PanelMap Map, GeoPoint? Taken = null);
