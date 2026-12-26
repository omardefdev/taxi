using System.Globalization;
using Taxi.Modules.Catalog.Application.Fares;
using Taxi.Modules.Catalog.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Catalog.Application.Records;

/// <summary>Manages the zones (F-15.3).</summary>
internal sealed class ZoneService(IZoneStore store, RecordChanges changes, OverlapRule overlaps, IAreaMemory memory) : IZones
{
    private const string Kind = "zone";

    public Task<ListPage<ZoneRow>> ListAsync(Actor actor, RecordFilter filter, PageRequest page, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.ServiceTypeView, Permissions.Catalog.ZoneManage);
        return store.ListAsync(filter, page, cancellationToken);
    }

    public async Task<IReadOnlyList<ZoneView>> ListAllAsync(Actor actor, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.ServiceTypeView, Permissions.Catalog.ZoneManage);
        return [.. (await store.ListAllAsync(cancellationToken)).Select(ViewOf)];
    }

    public async Task<ZoneView> GetAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.ServiceTypeView, Permissions.Catalog.ZoneManage);
        return ViewOf(await store.ReadAsync(id, cancellationToken) ?? throw new AppException(CommonErrors.NotFound));
    }

    public async Task<Guid> AddAsync(Actor actor, ZoneForm form, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.ZoneManage);
        var border = Read(form);
        var (id, now) = changes.New();
        var zone = new Zone { Id = id, Border = border, IsActive = form.IsActive, CreatedAt = now, UpdatedAt = now };
        zone.Name(PlaceName.Clean(form.NameArabic), PlaceName.Clean(form.NameEnglish));
        await changes.AddAsync(
            store,
            Kind,
            actor,
            zone,
            async record =>
            {
                if (await store.CountAsync(cancellationToken) >= IZones.Most)
                {
                    throw new AppException(CatalogErrors.ZoneLimitReached);
                }

                await store.RefuseTakenNameAsync(record, cancellationToken);
            },
            cancellationToken);
        memory.Forget();
        return id;
    }

    public Task ChangeAsync(Actor actor, Guid id, ZoneForm form, long rowVersion, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.ZoneManage);
        var border = Read(form);
        return ChangeAsync(
            actor,
            id,
            rowVersion,
            zone =>
            {
                zone.Name(PlaceName.Clean(form.NameArabic), PlaceName.Clean(form.NameEnglish));
                (zone.Border, zone.IsActive) = (border, form.IsActive);
            },
            cancellationToken);
    }

    public Task SwitchAsync(Actor actor, Guid id, bool isActive, long rowVersion, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.ZoneManage);
        return ChangeAsync(actor, id, rowVersion, zone => zone.IsActive = isActive, cancellationToken);
    }

    public async Task RemoveAsync(Actor actor, Guid id, long rowVersion, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.ZoneManage);
        await changes.RemoveAsync(store, Kind, actor, id, rowVersion, CatalogRecordKind.Zone, countVehicles: null, cancellationToken);
        memory.Forget();
    }

    public Task<IReadOnlyList<ZoneInfo>> ListCoveringAsync(GeoPoint point, CancellationToken cancellationToken) =>
        store.ListCoveringAsync(point, cancellationToken);

    private async Task ChangeAsync(Actor actor, Guid id, long rowVersion, Action<Zone> change, CancellationToken cancellationToken)
    {
        await changes.ChangeAsync(
            store,
            Kind,
            actor,
            id,
            rowVersion,
            zone =>
            {
                change(zone);
                return Task.CompletedTask;
            },
            async zone =>
            {
                await store.RefuseTakenNameAsync(zone, cancellationToken);
                await overlaps.RefuseAsync(zone, cancellationToken);
            },
            cancellationToken);
        memory.Forget();
    }

    /// <summary>Refuses a wrong form and returns its border. A crossing has a code of its own, with its place.</summary>
    private static GeoPolygon Read(ZoneForm form)
    {
        var validation = new Validation();
        form.Check(validation);
        var fault = form.Corners.Count > 0 ? ZoneBorder.FaultOf(form.Corners) : null;
        if (fault is not null and not { Kind: BorderFaultKind.Crossing })
        {
            validation.Add("corners", ErrorOf(fault));
        }

        validation.ThrowIfAny();
        return fault is null ? new(form.Corners) : throw new AppException(CatalogErrors.ZoneBorderCrosses) { At = fault.At };
    }

    /// <summary>The limits in words, because a number alone does not say what it counts.</summary>
    private static FieldError ErrorOf(BorderFault fault) => fault.Kind switch
    {
        BorderFaultKind.Corners => OutOfRange(
            $"لحدود المنطقة من {ZoneBorder.FewestCorners} إلى {ZoneBorder.MostCorners} نقطة.",
            $"A border has {ZoneBorder.FewestCorners} to {ZoneBorder.MostCorners} corners."),
        BorderFaultKind.Side => OutOfRange(
            $"المسافة بين النقطة {fault.FirstCorner} والنقطة التي تليها يجب أن تكون من {ZoneBorder.ShortestSideMetres} متر إلى {ZoneBorder.LongestSideMetres / 1000} كم.",
            $"Corner {fault.FirstCorner} and the next one must be {ZoneBorder.ShortestSideMetres} metre to {ZoneBorder.LongestSideMetres / 1000} km apart."),
        BorderFaultKind.Width => OutOfRange(
            $"المسافة بين أبعد نقطتين يجب ألا تزيد على {ZoneBorder.LargestWidthMetres / 1000} كم.",
            $"The two corners that are farthest from each other must be at most {ZoneBorder.LargestWidthMetres / 1000} km apart."),
        BorderFaultKind.Area => OutOfRange(
            $"مساحة المنطقة يجب ألا تقل عن {ZoneBorder.SmallestSquareMetres} متر مربع.",
            $"The area must be at least {ZoneBorder.SmallestSquareMetres} square metres."),
        _ => throw new ArgumentOutOfRangeException(nameof(fault)),
    };

    private static FieldError OutOfRange(FormattableString arabic, FormattableString english) => new(
        FieldError.OutOfRange(0, 0).Code, new(arabic.ToString(CultureInfo.InvariantCulture), english.ToString(CultureInfo.InvariantCulture)));

    private static ZoneView ViewOf(Zone zone) => new()
    {
        Id = zone.Id,
        Names = new(zone.NameArabic, zone.NameEnglish),
        Border = zone.Border,
        IsActive = zone.IsActive,
        RowVersion = zone.RowVersion,
    };
}
