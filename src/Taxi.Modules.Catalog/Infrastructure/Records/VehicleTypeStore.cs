using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Catalog.Application.Records;
using Taxi.Modules.Catalog.Domain;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Catalog.Infrastructure.Records;

/// <summary>Keeps the vehicle types in the table <c>catalog.vehicle_types</c>.</summary>
internal sealed class VehicleTypeStore(CatalogDbContext context) : NameStore<VehicleType>(context), IVehicleTypeStore
{
    public Task<ListPage<WithVehicles<VehicleType>>> ListAsync(string? text, PageRequest page, CancellationToken cancellationToken) =>
        ReadAsync(NewestFirst(Matching(text)), page, WithTheirVehicles, cancellationToken);

    public async Task<IReadOnlyList<VehicleType>> ListAllAsync(CancellationToken cancellationToken) => await Rows.ToListAsync(cancellationToken);

    public Task<WithVehicles<VehicleType>?> ReadAsync(Guid id, CancellationToken cancellationToken) =>
        WithTheirVehicles(Rows.Where(type => type.Id == id)).SingleOrDefaultAsync(cancellationToken);

    public Task<int> CountVehiclesAsync(Guid id, CancellationToken cancellationToken) =>
        Context.Vehicles.CountAsync(vehicle => vehicle.VehicleTypeId == id, cancellationToken);

    public Task<int> CountVehiclesAboveAsync(Guid id, int seats, CancellationToken cancellationToken) =>
        Context.Vehicles.CountAsync(vehicle => vehicle.VehicleTypeId == id && vehicle.ServiceType.Capacity > seats, cancellationToken);

    private IQueryable<WithVehicles<VehicleType>> WithTheirVehicles(IQueryable<VehicleType> types) =>
        types.Select(type => new WithVehicles<VehicleType>(type, Context.Vehicles.Count(vehicle => vehicle.VehicleTypeId == type.Id)));
}
