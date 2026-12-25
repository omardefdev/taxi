using Taxi.Modules.Catalog.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Catalog.Application.Records;

/// <summary>Manages the vehicle types (F-15.4).</summary>
internal sealed class VehicleTypeService(IVehicleTypeStore store, RecordChanges changes) : IVehicleTypes
{
    private const string Kind = "vehicle_type";

    public async Task<ListPage<VehicleTypeView>> ListAsync(Actor actor, string? text, PageRequest page, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.ServiceTypeView, Permissions.Catalog.VehicleManage);
        return (await store.ListAsync(text, page, cancellationToken)).Select(ViewOf);
    }

    public async Task<IReadOnlyList<RecordChoice>> ListChoicesAsync(Actor actor, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.ServiceTypeView, Permissions.Catalog.VehicleManage);
        return [.. (await store.ListAllAsync(cancellationToken)).OrderBy(type => type.NameArabicForm, StringComparer.Ordinal).Select(ChoiceOf)];
    }

    public async Task<VehicleTypeView> GetAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.ServiceTypeView, Permissions.Catalog.VehicleManage);
        return ViewOf(await store.ReadAsync(id, cancellationToken) ?? throw new AppException(CommonErrors.NotFound));
    }

    public Task<Guid> AddAsync(Actor actor, VehicleTypeForm form, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.VehicleManage);
        Check(form);
        var (id, now) = changes.New();
        var type = new VehicleType { Id = id, Seats = form.Seats!.Value, CreatedAt = now, UpdatedAt = now };
        type.Name(PlaceName.Clean(form.NameArabic), PlaceName.Clean(form.NameEnglish));
        return changes.AddAsync(store, Kind, actor, type, record => store.RefuseTakenNameAsync(record, cancellationToken), cancellationToken);
    }

    public Task ChangeAsync(Actor actor, Guid id, VehicleTypeForm form, long rowVersion, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.VehicleManage);
        Check(form);
        return changes.ChangeAsync(
            store,
            Kind,
            actor,
            id,
            rowVersion,
            type =>
            {
                type.Name(PlaceName.Clean(form.NameArabic), PlaceName.Clean(form.NameEnglish));
                type.Seats = form.Seats!.Value;
                return Task.CompletedTask;
            },
            async type =>
            {
                await store.RefuseTakenNameAsync(type, cancellationToken);
                SeatRule.Refuse(await store.CountVehiclesAboveAsync(id, type.Seats, cancellationToken));
            },
            cancellationToken);
    }

    public Task RemoveAsync(Actor actor, Guid id, long rowVersion, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.VehicleManage);
        return changes.RemoveAsync(
            store, Kind, actor, id, rowVersion, usedAs: null, () => store.CountVehiclesAsync(id, cancellationToken), cancellationToken);
    }

    /// <summary>The type as a form offers it, and as a vehicle shows it.</summary>
    internal static RecordChoice ChoiceOf(VehicleType type) =>
        new(type.Id, new(type.NameArabic, type.NameEnglish), type.Seats, IsActive: true);

    private static void Check(VehicleTypeForm form)
    {
        var validation = new Validation();
        form.Check(validation);
        validation.ThrowIfAny();
    }

    private static VehicleTypeView ViewOf(WithVehicles<VehicleType> found) => new()
    {
        Id = found.Record.Id,
        Names = new(found.Record.NameArabic, found.Record.NameEnglish),
        Seats = found.Record.Seats,
        Vehicles = found.Vehicles,
        RowVersion = found.Record.RowVersion,
    };
}
