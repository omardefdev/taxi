using Taxi.Modules.Catalog.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Catalog.Application.Records;

/// <summary>Manages the vehicles (F-15.4).</summary>
internal sealed class VehicleService(IVehicleStore store, RecordChanges changes) : IVehicles
{
    private const string Kind = "vehicle";

    public async Task<ListPage<VehicleView>> ListAsync(Actor actor, VehicleFilter filter, PageRequest page, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.ServiceTypeView, Permissions.Catalog.VehicleManage);
        return (await store.ListAsync(filter, page, cancellationToken)).Select(ViewOf);
    }

    public async Task<VehicleView> GetAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.ServiceTypeView, Permissions.Catalog.VehicleManage);
        return ViewOf(await store.ReadAsync(id, cancellationToken) ?? throw new AppException(CommonErrors.NotFound));
    }

    public Task<Guid> AddAsync(Actor actor, VehicleForm form, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.VehicleManage);
        Check(form);
        var (id, now) = changes.New();
        var vehicle = new Vehicle { Id = id, Colour = form.Colour!.Value, IsActive = form.IsActive, CreatedAt = now, UpdatedAt = now };
        return changes.AddAsync(
            store,
            Kind,
            actor,
            vehicle,
            async record =>
            {
                await FillAsync(record, form, cancellationToken);
                await CheckAsync(record, cancellationToken);
            },
            cancellationToken);
    }

    public Task ChangeAsync(Actor actor, Guid id, VehicleForm form, long rowVersion, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.VehicleManage);
        Check(form);
        return ChangeAsync(
            actor,
            id,
            rowVersion,
            vehicle =>
            {
                (vehicle.Colour, vehicle.IsActive) = (form.Colour!.Value, form.IsActive);
                return FillAsync(vehicle, form, cancellationToken);
            },
            cancellationToken);
    }

    public Task SwitchAsync(Actor actor, Guid id, bool isActive, long rowVersion, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.VehicleManage);
        return ChangeAsync(
            actor,
            id,
            rowVersion,
            vehicle =>
            {
                vehicle.IsActive = isActive;
                return Task.CompletedTask;
            },
            cancellationToken);
    }

    public Task RemoveAsync(Actor actor, Guid id, long rowVersion, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.VehicleManage);
        return changes.RemoveAsync(store, Kind, actor, id, rowVersion, CatalogRecordKind.Vehicle, countVehicles: null, cancellationToken);
    }

    public async Task<VehicleInfo?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await store.ReadAsync(id, cancellationToken) is { } vehicle ? InfoOf(vehicle) : null;

    public async Task<IReadOnlyDictionary<Guid, VehicleInfo>> FindAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        ids.Count == 0 ? new Dictionary<Guid, VehicleInfo>()
            : (await store.ListAsync(ids, cancellationToken)).ToDictionary(vehicle => vehicle.Id, InfoOf);

    public async Task<VehicleInfo?> FindByPlateAsync(string plate, CancellationToken cancellationToken) =>
        RecordText.PlatePartOf(plate) is { } form && await store.FindByPlateAsync(form, cancellationToken) is { } vehicle ? InfoOf(vehicle) : null;

    public async Task<IReadOnlyList<VehicleInfo>> ListByPlateAsync(string text, int most, CancellationToken cancellationToken) =>
        RecordText.PlatePartOf(text) is { } form
            ? [.. (await store.ListByPlateAsync(form, most, cancellationToken)).Select(InfoOf)]
            : [];

    private Task ChangeAsync(Actor actor, Guid id, long rowVersion, Func<Vehicle, Task> change, CancellationToken cancellationToken) =>
        changes.ChangeAsync(store, Kind, actor, id, rowVersion, change, vehicle => CheckAsync(vehicle, cancellationToken), cancellationToken);

    /// <summary>What the form says, except the colour and the flag. The types are those of this moment.</summary>
    private async Task FillAsync(Vehicle vehicle, VehicleForm form, CancellationToken cancellationToken)
    {
        vehicle.Label(PlaceName.Clean(Digits.ToWestern(form.Plate!)), PlaceName.Clean(form.Mark));
        var (vehicleType, serviceType) = await store.FindTypesAsync(form.VehicleTypeId!.Value, form.ServiceTypeId!.Value, cancellationToken);
        new Validation()
            .Require(vehicleType is not null, "vehicleType", FieldError.UnknownValue)
            .Require(serviceType is not null, "serviceType", FieldError.UnknownValue)
            .ThrowIfAny();
        vehicle.Take(vehicleType!, serviceType!);
    }

    /// <summary>The two rules of a vehicle with others: its seats, and its plate while it is active.</summary>
    private async Task CheckAsync(Vehicle vehicle, CancellationToken cancellationToken)
    {
        SeatRule.Refuse(vehicle.HasEnoughSeats ? 0 : 1);
        if (vehicle.IsActive && await store.IsPlateTakenAsync(vehicle, cancellationToken))
        {
            throw new AppException(CatalogErrors.PlateTaken);
        }
    }

    private static void Check(VehicleForm form)
    {
        var validation = new Validation();
        form.Check(validation);
        validation.ThrowIfAny();
    }

    private static VehicleInfo InfoOf(Vehicle vehicle) => new(
        vehicle.Id,
        vehicle.Plate,
        new(vehicle.VehicleType.NameArabic, vehicle.VehicleType.NameEnglish),
        vehicle.VehicleType.Seats,
        vehicle.Colour,
        vehicle.Mark,
        vehicle.ServiceTypeId,
        vehicle.IsActive);

    private static VehicleView ViewOf(Vehicle vehicle) => new()
    {
        Id = vehicle.Id,
        Plate = vehicle.Plate,
        VehicleType = VehicleTypeService.ChoiceOf(vehicle.VehicleType),
        ServiceType = ServiceTypeService.ChoiceOf(vehicle.ServiceType),
        Colour = vehicle.Colour,
        Mark = vehicle.Mark,
        IsActive = vehicle.IsActive,
        RowVersion = vehicle.RowVersion,
    };
}
