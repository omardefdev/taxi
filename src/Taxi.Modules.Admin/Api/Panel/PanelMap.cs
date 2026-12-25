using Taxi.Shared.Primitives;

namespace Taxi.Modules.Admin.Api.Panel;

/// <summary>
/// What a page gives to the view <c>_Map</c>. The action of the page carries <see cref="Taxi.Shared.Panel.ShowsMapAttribute"/>,
/// or the browser loads no map at all.
/// </summary>
internal sealed record PanelMap
{
    /// <summary>The middle of the map, or null for what <see cref="Fits"/> holds.</summary>
    public GeoPoint? Place { get; init; }

    /// <summary>The zoom, or null for the one of the first view.</summary>
    public double? Zoom { get; init; }

    public IReadOnlyList<PanelMarker> Markers { get; init; } = [];

    /// <summary>The line of a route, as <see cref="Taxi.Shared.Maps.RouteLine"/> writes it.</summary>
    public string? Line { get; init; }

    /// <summary>The two fields that a click on the map fills, or null when a click does nothing.</summary>
    public PanelPick? Pick { get; init; }

    /// <summary>Areas that the page shows. A click goes through them.</summary>
    public IReadOnlyList<PanelArea> Areas { get; init; } = [];

    /// <summary>The one area that a person draws, or null.</summary>
    public PanelDraw? Draw { get; init; }

    /// <summary>
    /// The places that the map shows together when it opens: the corners that are drawn, or the ones of every
    /// area and every marker. Without any, or with <see cref="Place"/>, they say nothing, and the map opens at its first view.
    /// </summary>
    public IReadOnlyList<GeoPoint> Fits =>
        Place is not null ? []
        : Draw is { Corners.Count: > 0 } ? Draw.Corners
        : [.. Areas.SelectMany(area => area.Corners), .. Markers.Select(marker => marker.Place)];
}

/// <summary>An area on the map.</summary>
/// <param name="Kind">Its look.</param>
/// <param name="Corners">Its corners in their order.</param>
/// <param name="Text">What stands on it, in the language of the page.</param>
internal sealed record PanelArea(PanelAreaKind Kind, IReadOnlyList<GeoPoint> Corners, string Text);

/// <summary>The looks of an area. Their colours are in <c>panel.css</c>.</summary>
internal enum PanelAreaKind
{
    Active,
    Inactive,

    /// <summary>One beside the area that is drawn. A corner that is dropped on one of its corners takes its place.</summary>
    Beside,
}

/// <summary>The drawing of one area. The field is what the form sends, and it works while no script runs.</summary>
/// <param name="Field">The <c>id</c> of the field with the corners, as <see cref="CornerText"/> writes them.</param>
/// <param name="Corners">What stands in the field, or nothing when it cannot be read.</param>
/// <param name="Crossing">Where the server found that the border crosses itself, or null.</param>
internal sealed record PanelDraw(string Field, IReadOnlyList<GeoPoint> Corners, GeoPoint? Crossing = null);

/// <summary>A place on the map.</summary>
/// <param name="Kind">What it is. The style of the panel gives each kind its look.</param>
/// <param name="Place">Where it is.</param>
/// <param name="Text">What stands beside it, in the language of the page.</param>
internal sealed record PanelMarker(PanelMarkerKind Kind, GeoPoint Place, string Text);

/// <summary>The kinds of the markers, the same as in the apps.</summary>
internal enum PanelMarkerKind
{
    Start,
    End,
    Vehicle,
    Place,
}

/// <summary>Two inputs of the same page, by their <c>id</c>.</summary>
internal sealed record PanelPick(string LatitudeField, string LongitudeField);
