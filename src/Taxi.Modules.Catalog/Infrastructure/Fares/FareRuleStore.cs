using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Catalog.Application.Fares;
using Taxi.Modules.Catalog.Domain;
using Taxi.Modules.Catalog.Infrastructure.Records;
using Taxi.Persistence;
using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Catalog.Infrastructure.Fares;

/// <summary>Keeps the versions in the table <c>catalog.fare_rule_versions</c>.</summary>
internal sealed class FareRuleStore(CatalogDbContext context) : RecordStore<FareRuleVersion>(context), IFareRuleStore
{
    private IQueryable<FareRuleVersion> Published => Rows.Where(version => version.State == FareRuleState.Published);

    public override Task<FareRuleVersion?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        Context.FareRuleVersions
            .Include(version => version.ServiceType)
            .Include(version => version.Zone)
            .SingleOrDefaultAsync(version => version.Id == id, cancellationToken);

    public Task<ListPage<FoundVersion>> ListAsync(FareRuleFilter filter, PageRequest page, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var versions = With(filter.Standing, now);
        if (filter.ServiceTypeId is { } serviceType)
        {
            versions = versions.Where(version => version.ServiceTypeId == serviceType);
        }

        if (filter.Zone is { Id: var zone })
        {
            versions = versions.Where(version => version.ZoneId == zone);
        }

        return ReadAsync(NewestFirst(versions), page, WithNames, cancellationToken);
    }

    public Task<FoundVersion?> ReadAsync(Guid id, CancellationToken cancellationToken) =>
        WithNames(Rows.Where(version => version.Id == id)).SingleOrDefaultAsync(cancellationToken);

    public async Task<(ServiceType? ServiceType, Zone? Zone)> FindSeriesAsync(
        Guid serviceTypeId, Guid? zoneId, CancellationToken cancellationToken) => (
        await Context.ServiceTypes.SingleOrDefaultAsync(type => type.Id == serviceTypeId, cancellationToken),
        zoneId is null ? null : await Context.Zones.SingleOrDefaultAsync(zone => zone.Id == zoneId, cancellationToken));

    public async Task<int> NextNumberAsync(FareRuleVersion version, CancellationToken cancellationToken) =>
        // A withdrawn version keeps its number, so no number stands for two versions.
        ((await Rows.Where(other => other.ServiceTypeId == version.ServiceTypeId && other.ZoneId == version.ZoneId)
            .MaxAsync(other => other.Number, cancellationToken)) ?? 0) + 1;

    public Task<bool> IsStartTakenAsync(FareRuleVersion version, CancellationToken cancellationToken) => Published.AnyAsync(
        other => other.ServiceTypeId == version.ServiceTypeId && other.ZoneId == version.ZoneId && other.EffectiveFrom == version.EffectiveFrom,
        cancellationToken);

    public Task<FareRuleVersion?> ReadInForceAsync(Guid serviceTypeId, Guid? zoneId, DateTimeOffset at, CancellationToken cancellationToken) =>
        Published
            .Where(version => version.ServiceTypeId == serviceTypeId && version.ZoneId == zoneId && version.EffectiveFrom <= at)
            .OrderByDescending(version => version.EffectiveFrom)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<FareRuleVersion>> ListInForceAsync(DateTimeOffset at, CancellationToken cancellationToken) =>
        await Published
            .Where(version => version.EffectiveFrom <= at)
            .GroupBy(version => new { version.ServiceTypeId, version.ZoneId })
            .Select(series => series.OrderByDescending(version => version.EffectiveFrom).First())
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<FoundVersion>> ListPublishedAsync(DateTimeOffset now, CancellationToken cancellationToken) =>
        await WithNames(With(FareRuleStanding.InForce, now).Concat(With(FareRuleStanding.Planned, now))
                .OrderBy(version => version.ServiceType.Order)
                .ThenBy(version => version.ServiceType.CreatedAt)
                .ThenBy(version => version.ServiceTypeId)
                .ThenBy(version => version.ZoneId != null)
                .ThenBy(version => version.Zone!.CreatedAt)
                .ThenBy(version => version.ZoneId)
                .ThenBy(version => version.EffectiveFrom))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Guid>> ListCarriedAsync(Guid zoneId, CancellationToken cancellationToken) =>
        await Published.Where(version => version.ZoneId == zoneId).Select(version => version.ServiceTypeId).Distinct().ToListAsync(cancellationToken);

    public Task<RecordNames?> FindOverlappingAsync(Zone zone, IReadOnlyList<Guid> serviceTypes, CancellationToken cancellationToken)
    {
        var (id, border) = (zone.Id, zone.Border);
        return Context.Zones.AsNoTracking()
            .Where(other => other.IsActive && other.Id != id && GeoPolygons.Overlap(other.Border, border)
                && Published.Any(version => version.ZoneId == other.Id && serviceTypes.Contains(version.ServiceTypeId)))
            .OrderBy(other => other.CreatedAt).ThenBy(other => other.Id)
            .Select(other => new RecordNames(other.NameArabic, other.NameEnglish))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<bool> IsOfServiceTypeAsync(Guid serviceTypeId, CancellationToken cancellationToken) =>
        Rows.AnyAsync(version => version.ServiceTypeId == serviceTypeId, cancellationToken);

    public Task<bool> IsOfZoneAsync(Guid zoneId, CancellationToken cancellationToken) =>
        Rows.AnyAsync(version => version.ZoneId == zoneId, cancellationToken);

    /// <summary>The versions with one of the five words. <see cref="FareRuleVersion.StandingAt"/> says the same of one of them.</summary>
    private IQueryable<FareRuleVersion> With(FareRuleStanding? standing, DateTimeOffset now) => standing switch
    {
        null => Rows,
        FareRuleStanding.Draft => Rows.Where(version => version.State == FareRuleState.Draft),
        FareRuleStanding.Withdrawn => Rows.Where(version => version.State == FareRuleState.Withdrawn),
        FareRuleStanding.Planned => Published.Where(version => version.EffectiveFrom > now),
        FareRuleStanding.Ended => Published.Where(version => Published.Any(other => other.EffectiveFrom <= now
            && other.ServiceTypeId == version.ServiceTypeId && other.ZoneId == version.ZoneId && other.EffectiveFrom > version.EffectiveFrom)),
        FareRuleStanding.InForce => Published.Where(version => version.EffectiveFrom <= now && !Published.Any(other => other.EffectiveFrom <= now
            && other.ServiceTypeId == version.ServiceTypeId && other.ZoneId == version.ZoneId && other.EffectiveFrom > version.EffectiveFrom)),
        _ => throw new ArgumentOutOfRangeException(nameof(standing)),
    };

    /// <summary>The names alone, because a zone has a border of up to 500 corners.</summary>
    private IQueryable<FoundVersion> WithNames(IQueryable<FareRuleVersion> versions) => versions.Select(version => new FoundVersion(
        version,
        new(version.ServiceType.NameArabic, version.ServiceType.NameEnglish),
        version.Zone == null ? null : new(version.Zone.NameArabic, version.Zone.NameEnglish),
        Published
            .Where(other => other.ServiceTypeId == version.ServiceTypeId && other.ZoneId == version.ZoneId && other.EffectiveFrom > version.EffectiveFrom)
            .Min(other => other.EffectiveFrom)));
}
