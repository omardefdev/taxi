using Taxi.Shared.Staff;

namespace Taxi.Shared.Dispatch;

/// <summary>What staff do in the search for a driver (F-16.3). The module Dispatch answers.</summary>
public interface IStaffDispatch
{
    /// <summary>
    /// Offers a searching trip to a driver whom a staff member chose, in every mode of dispatch, and returns the
    /// identifier of the offer. The open offers of the trip are withdrawn, and the search sends no other one while this
    /// one is open. The driver answers it as every other one. It needs <c>perm.dispatch.trip.assign</c> and writes an
    /// entry into the audit log.
    /// </summary>
    /// <remarks>
    /// Fails with <c>dispatch.trip_not_searching</c>, or with <c>dispatch.driver_not_available</c>, whose
    /// <see cref="Errors.AppException.Reason"/> says which condition failed. After a refusal nothing was withdrawn.
    /// </remarks>
    Task<Guid> OfferAsync(Actor actor, Guid tripId, Guid driverId, CancellationToken cancellationToken);
}
