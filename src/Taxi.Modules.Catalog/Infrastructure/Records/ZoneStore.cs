using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Catalog.Application.Records;
using Taxi.Modules.Catalog.Domain;
using Taxi.Persistence;
using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Catalog.Infrastructure.Records;

/// <summary>Keeps the zones in the table <c>catalog.zones</c>, and asks the database about them.</summary>
internal sealed class ZoneStore(CatalogDbContext context) : NameStore<Zone>(context), IZoneStore
{
    public async Task<ListPage<ZoneRow>> ListAsync(RecordFilter filter, PageRequest page, CancellationToken cancellationToken)
    {
        var zones = NewestFirst(Matching(filter.Text).Where(zone => filter.IsActive == null || zone.IsActive == filter.IsActive));
        var found = await ReadAsync(
            zones, page, shown => shown.Select(zone => new { Zone = zone, SquareMetres = GeoPolygons.SquareMetres(zone.Border) }), cancellationToken);
        var ids = found.Rows.Select(row => row.Zone.Id).ToList();
        var pairs = await (
            from zone in Rows
            from other in Rows
            where ids.Contains(zone.Id) && other.Id != zone.Id && GeoPolygons.Overlap(zone.Border, other.Border)
            orderby other.CreatedAt, other.Id
            select new { zone.Id, other.NameArabic, other.NameEnglish }).ToListAsync(cancellationToken);
        var overlaps = pairs.ToLookup(pair => pair.Id, pair => new RecordNames(pair.NameArabic, pair.NameEnglish));
        return found.Select(row => new ZoneRow
        {
            Id = row.Zone.Id,
            Names = new(row.Zone.NameArabic, row.Zone.NameEnglish),
            Corners = row.Zone.Border.Corners.Count,
            SquareMetres = row.SquareMetres,
            Overlaps = [.. overlaps[row.Zone.Id]],
            IsActive = row.Zone.IsActive,
            RowVersion = row.Zone.RowVersion,
        });
    }

    public async Task<IReadOnlyList<Zone>> ListAllAsync(CancellationToken cancellationToken) =>
        await OldestFirst(Rows).ToListAsync(cancellationToken);

    public Task<Zone?> ReadAsync(Guid id, CancellationToken cancellationToken) =>
        Rows.SingleOrDefaultAsync(zone => zone.Id == id, cancellationToken);

    public Task<int> CountAsync(CancellationToken cancellationToken) => Rows.CountAsync(cancellationToken);

    public Task<IReadOnlyList<ZoneInfo>> ListNamesAsync(CancellationToken cancellationToken) => ListNamesAsync(Rows, cancellationToken);

    public Task<IReadOnlyList<ZoneInfo>> ListCoveringAsync(GeoPoint point, CancellationToken cancellationToken) =>
        ListNamesAsync(Rows.Where(zone => zone.IsActive && GeoPolygons.Covers(zone.Border, point)), cancellationToken);

    public Task<bool> IsAnyActiveAsync(CancellationToken cancellationToken) => Rows.AnyAsync(zone => zone.IsActive, cancellationToken);

    public async Task<IReadOnlyList<(GeoPoint Middle, double SquareMetres)>> ListMiddlesAsync(CancellationToken cancellationToken) =>
        [.. (await Rows
            .Where(zone => zone.IsActive)
            .Select(zone => new { Middle = GeoPolygons.MiddleOf(zone.Border), SquareMetres = GeoPolygons.SquareMetres(zone.Border) })
            .ToListAsync(cancellationToken)).Select(zone => (zone.Middle, zone.SquareMetres))];

    private static async Task<IReadOnlyList<ZoneInfo>> ListNamesAsync(IQueryable<Zone> zones, CancellationToken cancellationToken) =>
        await OldestFirst(zones).Select(zone => new ZoneInfo(zone.Id, new(zone.NameArabic, zone.NameEnglish))).ToListAsync(cancellationToken);

    private static IOrderedQueryable<Zone> OldestFirst(IQueryable<Zone> zones) => zones.OrderBy(zone => zone.CreatedAt).ThenBy(zone => zone.Id);
}
