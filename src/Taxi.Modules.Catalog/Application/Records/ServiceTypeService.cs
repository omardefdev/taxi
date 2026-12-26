using Taxi.Modules.Catalog.Application.Fares;
using Taxi.Modules.Catalog.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Catalog.Application.Records;

/// <summary>Manages the service types (F-15.1).</summary>
internal sealed class ServiceTypeService(IServiceTypeStore store, RecordChanges changes, IFareRulesInForce fareRules) : IServiceTypes
{
    private const string Kind = "service_type";

    public async Task<ListPage<ServiceTypeView>> ListAsync(Actor actor, RecordFilter filter, PageRequest page, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.ServiceTypeView, Permissions.Catalog.ServiceTypeManage);
        var found = await store.ListAsync(filter, page, cancellationToken);
        var priced = await fareRules.ListServiceTypesAsync(cancellationToken);
        return found.Select(row => ViewOf(row, priced));
    }

    public async Task<IReadOnlyList<RecordChoice>> ListChoicesAsync(Actor actor, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.ServiceTypeView, Permissions.Catalog.ServiceTypeManage, Permissions.Catalog.VehicleManage);
        return [.. (await store.ListAllAsync(cancellationToken)).Select(ChoiceOf)];
    }

    public async Task<ServiceTypeView> GetAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.ServiceTypeView, Permissions.Catalog.ServiceTypeManage);
        var found = await store.ReadAsync(id, cancellationToken) ?? throw new AppException(CommonErrors.NotFound);
        return ViewOf(found, await fareRules.ListServiceTypesAsync(cancellationToken));
    }

    public Task<Guid> AddAsync(Actor actor, ServiceTypeForm form, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.ServiceTypeManage);
        Check(form);
        var (id, now) = changes.New();
        var type = new ServiceType
        {
            Id = id,
            Capacity = form.Capacity!.Value,
            Order = form.Order!.Value,
            Mode = form.Mode!.Value,
            IsActive = form.IsActive,
            CreatedAt = now,
            UpdatedAt = now,
        };
        type.Name(PlaceName.Clean(form.NameArabic), PlaceName.Clean(form.NameEnglish));
        return changes.AddAsync(store, Kind, actor, type, record => store.RefuseTakenNameAsync(record, cancellationToken), cancellationToken);
    }

    public Task ChangeAsync(Actor actor, Guid id, ServiceTypeForm form, long rowVersion, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.ServiceTypeManage);
        Check(form);
        return ChangeAsync(
            actor,
            id,
            rowVersion,
            type =>
            {
                type.Name(PlaceName.Clean(form.NameArabic), PlaceName.Clean(form.NameEnglish));
                type.Capacity = form.Capacity!.Value;
                type.Order = form.Order!.Value;
                type.Mode = form.Mode!.Value;
                type.IsActive = form.IsActive;
            },
            cancellationToken);
    }

    public Task SwitchAsync(Actor actor, Guid id, bool isActive, long rowVersion, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.ServiceTypeManage);
        return ChangeAsync(actor, id, rowVersion, type => type.IsActive = isActive, cancellationToken);
    }

    public Task RemoveAsync(Actor actor, Guid id, long rowVersion, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.ServiceTypeManage);
        return changes.RemoveAsync(
            store, Kind, actor, id, rowVersion, CatalogRecordKind.ServiceType, () => store.CountVehiclesAsync(id, cancellationToken), cancellationToken);
    }

    public async Task<ServiceTypeInfo?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await store.ReadAsync(id, cancellationToken) is { Record: var type } ? InfoOf(type) : null;

    public async Task<IReadOnlyList<ServiceTypeInfo>> ListActiveAsync(CancellationToken cancellationToken) =>
        [.. (await store.ListAllAsync(cancellationToken)).Where(type => type.IsActive).Select(InfoOf)];

    /// <summary>The type as a form offers it, and as a vehicle shows it.</summary>
    internal static RecordChoice ChoiceOf(ServiceType type) =>
        new(type.Id, new(type.NameArabic, type.NameEnglish), type.Capacity, type.IsActive);

    private Task ChangeAsync(Actor actor, Guid id, long rowVersion, Action<ServiceType> change, CancellationToken cancellationToken) =>
        changes.ChangeAsync(
            store,
            Kind,
            actor,
            id,
            rowVersion,
            type =>
            {
                change(type);
                return Task.CompletedTask;
            },
            async type =>
            {
                await store.RefuseTakenNameAsync(type, cancellationToken);
                SeatRule.Refuse(await store.CountVehiclesBelowAsync(id, type.Capacity, cancellationToken));
            },
            cancellationToken);

    private static void Check(ServiceTypeForm form)
    {
        var validation = new Validation();
        form.Check(validation);
        validation.ThrowIfAny();
    }

    private static ServiceTypeInfo InfoOf(ServiceType type) =>
        new(type.Id, new(type.NameArabic, type.NameEnglish), type.Capacity, type.Mode, type.IsActive);

    private static ServiceTypeView ViewOf(WithVehicles<ServiceType> found, IReadOnlySet<Guid> priced) => new()
    {
        Id = found.Record.Id,
        Names = new(found.Record.NameArabic, found.Record.NameEnglish),
        Capacity = found.Record.Capacity,
        Order = found.Record.Order,
        Mode = found.Record.Mode,
        IsActive = found.Record.IsActive,
        Vehicles = found.Vehicles,
        HasFareRule = priced.Contains(found.Record.Id),
        RowVersion = found.Record.RowVersion,
    };
}
