using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Catalog.Application.Records;
using Taxi.Modules.Catalog.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Catalog.Infrastructure.Records;

/// <summary>Keeps the vehicles in the table <c>catalog.vehicles</c>.</summary>
internal sealed class VehicleStore(CatalogDbContext context) : RecordStore<Vehicle>(context), IVehicleStore
{
    public override Task<Vehicle?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        WithTypes(Context.Vehicles).SingleOrDefaultAsync(vehicle => vehicle.Id == id, cancellationToken);

    public Task<ListPage<Vehicle>> ListAsync(VehicleFilter filter, PageRequest page, CancellationToken cancellationToken)
    {
        var vehicles = Rows.Where(vehicle =>
            (filter.IsActive == null || vehicle.IsActive == filter.IsActive)
            && (filter.ServiceTypeId == null || vehicle.ServiceTypeId == filter.ServiceTypeId)
            && (filter.VehicleTypeId == null || vehicle.VehicleTypeId == filter.VehicleTypeId));
        if (!string.IsNullOrWhiteSpace(filter.Text))
        {
            var (mark, plate) = (RecordText.PartOf(filter.Text), RecordText.PlatePartOf(filter.Text));
            vehicles = plate is null
                ? vehicles.Where(vehicle => vehicle.MarkForm!.Contains(mark))
                : vehicles.Where(vehicle => vehicle.MarkForm!.Contains(mark) || vehicle.PlateForm.Contains(plate));
        }

        return ReadAsync(NewestFirst(vehicles), page, WithTypes, cancellationToken);
    }

    public Task<Vehicle?> ReadAsync(Guid id, CancellationToken cancellationToken) =>
        WithTypes(Rows).SingleOrDefaultAsync(vehicle => vehicle.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Vehicle>> ListAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        await WithTypes(Rows).Where(vehicle => ids.Contains(vehicle.Id)).ToListAsync(cancellationToken);

    public Task<Vehicle?> FindByPlateAsync(string form, CancellationToken cancellationToken) =>
        WithTypes(Rows).SingleOrDefaultAsync(vehicle => vehicle.IsActive && vehicle.PlateForm == form, cancellationToken);

    public async Task<IReadOnlyList<Vehicle>> ListByPlateAsync(string form, int most, CancellationToken cancellationToken) =>
        await WithTypes(Rows)
            .Where(vehicle => vehicle.IsActive && vehicle.PlateForm.StartsWith(form))
            .OrderBy(vehicle => vehicle.PlateForm)
            .Take(most)
            .ToListAsync(cancellationToken);

    public Task<bool> IsPlateTakenAsync(Vehicle vehicle, CancellationToken cancellationToken) =>
        Rows.AnyAsync(other => other.IsActive && other.Id != vehicle.Id && other.PlateForm == vehicle.PlateForm, cancellationToken);

    public async Task<(VehicleType? VehicleType, ServiceType? ServiceType)> FindTypesAsync(
        Guid vehicleTypeId, Guid serviceTypeId, CancellationToken cancellationToken) => (
        await Context.VehicleTypes.SingleOrDefaultAsync(type => type.Id == vehicleTypeId, cancellationToken),
        await Context.ServiceTypes.SingleOrDefaultAsync(type => type.Id == serviceTypeId, cancellationToken));

    private static IQueryable<Vehicle> WithTypes(IQueryable<Vehicle> vehicles) =>
        vehicles.Include(vehicle => vehicle.VehicleType).Include(vehicle => vehicle.ServiceType);
}
