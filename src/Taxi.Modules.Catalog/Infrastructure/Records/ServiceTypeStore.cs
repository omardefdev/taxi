using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Catalog.Application.Records;
using Taxi.Modules.Catalog.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Catalog.Infrastructure.Records;

/// <summary>Keeps the service types in the table <c>catalog.service_types</c>.</summary>
internal sealed class ServiceTypeStore(CatalogDbContext context) : NameStore<ServiceType>(context), IServiceTypeStore
{
    public Task<ListPage<WithVehicles<ServiceType>>> ListAsync(RecordFilter filter, PageRequest page, CancellationToken cancellationToken)
    {
        var types = Matching(filter.Text).Where(type => filter.IsActive == null || type.IsActive == filter.IsActive);
        return ReadAsync(InOrder(types), page, WithTheirVehicles, cancellationToken);
    }

    public async Task<IReadOnlyList<ServiceType>> ListAllAsync(CancellationToken cancellationToken) =>
        await InOrder(Rows).ToListAsync(cancellationToken);

    public Task<WithVehicles<ServiceType>?> ReadAsync(Guid id, CancellationToken cancellationToken) =>
        WithTheirVehicles(Rows.Where(type => type.Id == id)).SingleOrDefaultAsync(cancellationToken);

    public Task<int> CountVehiclesAsync(Guid id, CancellationToken cancellationToken) =>
        Context.Vehicles.CountAsync(vehicle => vehicle.ServiceTypeId == id, cancellationToken);

    public Task<int> CountVehiclesBelowAsync(Guid id, int capacity, CancellationToken cancellationToken) =>
        Context.Vehicles.CountAsync(vehicle => vehicle.ServiceTypeId == id && vehicle.VehicleType.Seats < capacity, cancellationToken);

    private static IOrderedQueryable<ServiceType> InOrder(IQueryable<ServiceType> types) =>
        types.OrderBy(type => type.Order).ThenBy(type => type.CreatedAt).ThenBy(type => type.Id);

    private IQueryable<WithVehicles<ServiceType>> WithTheirVehicles(IQueryable<ServiceType> types) =>
        types.Select(type => new WithVehicles<ServiceType>(type, Context.Vehicles.Count(vehicle => vehicle.ServiceTypeId == type.Id)));
}
