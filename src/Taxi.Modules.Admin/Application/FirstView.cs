using Taxi.Shared.Catalog;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Admin.Application;

/// <summary>
/// How a map opens, in both apps and in the panel (D-229): in the middle of the active zones, or at the
/// view of the configuration while no zone is active. The zoom is always the one of the configuration.
/// </summary>
internal sealed class FirstView(ClientMap map, IServiceArea area)
{
    /// <summary>The zoom. It does not follow the zones.</summary>
    public double Zoom => map.FirstZoom;

    /// <summary>The place in the middle.</summary>
    public async ValueTask<GeoPoint> GetPlaceAsync(CancellationToken cancellationToken) =>
        await area.GetMiddleAsync(cancellationToken) ?? map.FirstPlace;
}
