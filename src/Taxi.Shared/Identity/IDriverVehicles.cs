using Taxi.Shared.Staff;

namespace Taxi.Shared.Identity;

/// <summary>
/// With which vehicle a driver works (PLAN-18 section 3.12). The account of the driver names it. Nothing here asks for a
/// permit, and nothing keeps two drivers from one vehicle: PLAN-33 does.
/// </summary>
public interface IDriverVehicles
{
    /// <summary>
    /// The vehicle of each of these drivers, in one question. A driver without one is not in the answer. Whether the
    /// vehicle is switched on is for <see cref="Catalog.IVehicles"/> to say.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, Guid>> FindAsync(IReadOnlyCollection<Guid> drivers, CancellationToken cancellationToken);

    /// <summary>
    /// Gives a driver a vehicle, or takes his away. It needs <c>perm.identity.driver.manage</c>, and a change writes an
    /// entry into the audit log. <c>common.not_found</c> for a driver whom nobody knows, and
    /// <c>common.validation_failed</c> for such a vehicle.
    /// </summary>
    /// <param name="actor">Who does it.</param>
    /// <param name="driverId">The account of the driver.</param>
    /// <param name="vehicleId">The vehicle, or null for none.</param>
    /// <param name="cancellationToken">Ends the change.</param>
    Task SetAsync(Actor actor, Guid driverId, Guid? vehicleId, CancellationToken cancellationToken);
}
