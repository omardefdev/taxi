using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;
using Taxi.Shared.Settings;

namespace Taxi.Modules.Catalog.Application.Records;

/// <summary>Answers from the zones and the setting (PLAN-14 section 3.4).</summary>
internal sealed class ServiceArea(IZoneStore zones, IAreaMemory memory, ISettings settings) : IServiceArea
{
    public async Task<bool> IsServedAsync(GeoPoint point, CancellationToken cancellationToken) =>
        !await settings.GetAsync(CatalogSettings.ServiceAreaRequired, cancellationToken)
        || (await zones.ListCoveringAsync(point, cancellationToken)).Count > 0;

    public async Task RequireServedAsync(GeoPoint point, CancellationToken cancellationToken)
    {
        if (!await IsServedAsync(point, cancellationToken))
        {
            throw new AppException(CatalogErrors.OutsideServiceArea);
        }
    }

    public async Task<bool> IsClosedAsync(CancellationToken cancellationToken) =>
        await settings.GetAsync(CatalogSettings.ServiceAreaRequired, cancellationToken)
        && !await zones.IsAnyActiveAsync(cancellationToken);

    public ValueTask<GeoPoint?> GetMiddleAsync(CancellationToken cancellationToken) => memory.GetMiddleAsync(cancellationToken);
}
