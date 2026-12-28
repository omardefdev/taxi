using Taxi.Modules.Catalog.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Catalog.Application.Records;

/// <summary>Where the vehicle types are kept.</summary>
internal interface IVehicleTypeStore : INameStore<VehicleType>
{
    /// <summary>One page of the types, the newest first.</summary>
    Task<ListPage<WithVehicles<VehicleType>>> ListAsync(string? text, PageRequest page, CancellationToken cancellationToken);

    /// <summary>Every type, only to read.</summary>
    Task<IReadOnlyList<VehicleType>> ListAllAsync(CancellationToken cancellationToken);

    /// <summary>One type, only to read, or null.</summary>
    Task<WithVehicles<VehicleType>?> ReadAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>How many vehicles have the type.</summary>
    Task<int> CountVehiclesAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>How many vehicles of the type have a service type that takes more passengers than this.</summary>
    Task<int> CountVehiclesAboveAsync(Guid id, int seats, CancellationToken cancellationToken);
}

/// <summary>Where the vehicles are kept.</summary>
internal interface IVehicleStore : IRecordStore<Vehicle>
{
    /// <summary>One page of the vehicles with their types, the newest first.</summary>
    Task<ListPage<Vehicle>> ListAsync(VehicleFilter filter, PageRequest page, CancellationToken cancellationToken);

    /// <summary>One vehicle with its types, only to read, or null.</summary>
    Task<Vehicle?> ReadAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>These vehicles with their types, only to read.</summary>
    Task<IReadOnlyList<Vehicle>> ListAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    /// <summary>The active vehicle with this compared form of a plate, only to read, or null.</summary>
    Task<Vehicle?> FindByPlateAsync(string form, CancellationToken cancellationToken);

    /// <summary>The active vehicles with a plate that begins with a compared form, by their plate.</summary>
    Task<IReadOnlyList<Vehicle>> ListByPlateAsync(string form, int most, CancellationToken cancellationToken);

    /// <summary>Whether another active vehicle has this compared form of a plate.</summary>
    Task<bool> IsPlateTakenAsync(Vehicle vehicle, CancellationToken cancellationToken);

    /// <summary>The two types that a vehicle takes inside a step. Each is null when it is not there.</summary>
    Task<(VehicleType? VehicleType, ServiceType? ServiceType)> FindTypesAsync(
        Guid vehicleTypeId, Guid serviceTypeId, CancellationToken cancellationToken);
}
