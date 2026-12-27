using Taxi.Shared.Primitives;

namespace Taxi.Shared.Catalog;

/// <summary>
/// The service area: the active zones together, while <c>cfg.maps.service_area_required</c> is on
/// (F-05 BR-3). While it is off, a trip may start everywhere.
/// </summary>
public interface IServiceArea
{
    /// <summary>Whether a trip may start at a point.</summary>
    Task<bool> IsServedAsync(GeoPoint point, CancellationToken cancellationToken);

    /// <summary>Fails with <c>catalog.outside_service_area</c> when no trip may start at a point.</summary>
    Task RequireServedAsync(GeoPoint point, CancellationToken cancellationToken);

    /// <summary>Whether no trip can start anywhere: the setting is on, and no zone is active.</summary>
    Task<bool> IsClosedAsync(CancellationToken cancellationToken);

    /// <summary>The middle of the active zones, or null while none is active. It is at most half a minute old.</summary>
    ValueTask<GeoPoint?> GetMiddleAsync(CancellationToken cancellationToken);
}
