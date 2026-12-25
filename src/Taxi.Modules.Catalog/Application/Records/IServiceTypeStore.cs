using Taxi.Modules.Catalog.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Catalog.Application.Records;

/// <summary>Where the service types are kept.</summary>
internal interface IServiceTypeStore : INameStore<ServiceType>
{
    /// <summary>One page of the types in their order.</summary>
    Task<ListPage<WithVehicles<ServiceType>>> ListAsync(RecordFilter filter, PageRequest page, CancellationToken cancellationToken);

    /// <summary>Every type in its order, only to read.</summary>
    Task<IReadOnlyList<ServiceType>> ListAllAsync(CancellationToken cancellationToken);

    /// <summary>One type, only to read, or null.</summary>
    Task<WithVehicles<ServiceType>?> ReadAsync(Guid id, CancellationToken cancellationToken);
}

/// <summary>A type with the number of the vehicles that have it.</summary>
internal sealed record WithVehicles<TRecord>(TRecord Record, int Vehicles);
