using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.Shared.Maps;

/// <summary>
/// Where a client finds the map, and how a map opens (conventions section 16). The configuration of
/// the server says both. The apps get them with their settings, and the panel reads them here.
/// </summary>
/// <param name="Address">The address of the map service as a client reaches it, without a slash at its end.</param>
/// <param name="FirstPlace">The place in the middle of the first view while no zone is active.</param>
/// <param name="FirstZoom">The zoom of the first view, from <see cref="SmallestZoom"/> to <see cref="LargestZoom"/>.</param>
public sealed record ClientMap(string Address, GeoPoint FirstPlace, double FirstZoom)
{
    /// <summary>The whole country fits into the window.</summary>
    public const double SmallestZoom = 5;

    /// <summary>One building fills the window. The tiles end at 14, and the clients draw the rest from them.</summary>
    public const double LargestZoom = 19;

    /// <summary>The address of the style of a language, the only address of the map that a client knows.</summary>
    public string StyleIn(Language language) => $"{Address}/style/taxi-{Languages.CodeOf(language)}";
}
