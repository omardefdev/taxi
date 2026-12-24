using Taxi.Shared.Primitives;

namespace Taxi.Modules.Admin.Api.Panel;

/// <summary>
/// What a page gives to the view <c>_Map</c>. The action of the page carries <see cref="Taxi.Shared.Panel.ShowsMapAttribute"/>,
/// or the browser loads no map at all.
/// </summary>
internal sealed record PanelMap
{
    /// <summary>The middle of the map, or null for the first view of the configuration.</summary>
    public GeoPoint? Place { get; init; }

    /// <summary>The zoom, or null for the one of the first view.</summary>
    public double? Zoom { get; init; }

    public IReadOnlyList<PanelMarker> Markers { get; init; } = [];

    /// <summary>The line of a route, as <see cref="Taxi.Shared.Maps.RouteLine"/> writes it.</summary>
    public string? Line { get; init; }

    /// <summary>The two fields that a click on the map fills, or null when a click does nothing.</summary>
    public PanelPick? Pick { get; init; }
}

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
