using Taxi.Modules.Catalog.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Catalog.Application.Records;

/// <summary>Where the zones are kept.</summary>
internal interface IZoneStore : INameStore<Zone>
{
    /// <summary>One page of the zones with their area and their overlaps, the newest first.</summary>
    Task<ListPage<ZoneRow>> ListAsync(RecordFilter filter, PageRequest page, CancellationToken cancellationToken);

    /// <summary>Every zone, the oldest first, only to read.</summary>
    Task<IReadOnlyList<Zone>> ListAllAsync(CancellationToken cancellationToken);

    /// <summary>The names of every zone, the oldest first.</summary>
    Task<IReadOnlyList<ZoneInfo>> ListNamesAsync(CancellationToken cancellationToken);

    /// <summary>One zone, only to read, or null.</summary>
    Task<Zone?> ReadAsync(Guid id, CancellationToken cancellationToken);

    Task<int> CountAsync(CancellationToken cancellationToken);

    /// <summary>The active zones that hold a point, the oldest first.</summary>
    Task<IReadOnlyList<ZoneInfo>> ListCoveringAsync(GeoPoint point, CancellationToken cancellationToken);

    /// <summary>Whether a zone is active at all.</summary>
    Task<bool> IsAnyActiveAsync(CancellationToken cancellationToken);

    /// <summary>The middle and the area of each active zone.</summary>
    Task<IReadOnlyList<(GeoPoint Middle, double SquareMetres)>> ListMiddlesAsync(CancellationToken cancellationToken);
}

/// <summary>
/// The middle of the active zones in memory. Every app asks for it with its settings, and every map of the
/// panel, so the table is read once in half a minute at most.
/// </summary>
internal interface IAreaMemory
{
    /// <summary>The middle, or null while no zone is active.</summary>
    ValueTask<GeoPoint?> GetMiddleAsync(CancellationToken cancellationToken);

    /// <summary>After a change of a zone, so that this process sees it at once.</summary>
    void Forget();
}
