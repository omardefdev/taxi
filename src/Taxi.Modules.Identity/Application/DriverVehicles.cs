using Taxi.Shared.Audit;
using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;
using Taxi.Shared.Identity;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Identity.Application;

/// <summary>The vehicles of the drivers, in their accounts.</summary>
internal sealed class DriverVehicles(IUnitOfWork work, IAccountStore accounts, IVehicles vehicles, IAuditLog audit) : IDriverVehicles
{
    public async Task<IReadOnlyDictionary<Guid, Guid>> FindAsync(IReadOnlyCollection<Guid> drivers, CancellationToken cancellationToken) =>
        drivers.Count == 0 ? new Dictionary<Guid, Guid>() : await accounts.FindVehiclesAsync(drivers, cancellationToken);

    public async Task SetAsync(Actor actor, Guid driverId, Guid? vehicleId, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Identity.DriverManage);
        // Before the transaction, so that this never holds two connections.
        if (vehicleId is { } asked && await vehicles.FindAsync(asked, cancellationToken) is null)
        {
            throw Validation.Failure("vehicle", FieldError.UnknownValue);
        }

        await work.RunAsync<bool>(
            null,
            async () =>
            {
                var driver = await accounts.TryLockDriverAsync(driverId, cancellationToken) ?? throw new AppException(CommonErrors.NotFound);
                if (driver.VehicleId == vehicleId)
                {
                    return false;
                }

                audit.Record(actor, new(
                    "identity.driver.vehicle_changed",
                    "driver",
                    driverId.ToString(),
                    AuditChange.Of("vehicle", driver.VehicleId?.ToString(), vehicleId?.ToString())));
                driver.Drive(vehicleId);
                return true;
            },
            cancellationToken);
    }
}

/// <summary>Keeps a vehicle in the catalog as long as a driver has it.</summary>
internal sealed class DriverVehicleUse(IAccountStore accounts) : ICatalogUse
{
    public LocalizedText Reason { get; } = new("يعمل بها سائق.", "A driver works with it.");

    public Task<bool> IsUsedAsync(CatalogRecordKind kind, Guid id, CancellationToken cancellationToken) =>
        kind == CatalogRecordKind.Vehicle ? accounts.HasDriverOfAsync(id, cancellationToken) : Task.FromResult(false);
}
