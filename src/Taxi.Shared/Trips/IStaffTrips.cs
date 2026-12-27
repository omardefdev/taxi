using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;

namespace Taxi.Shared.Trips;

/// <summary>
/// What staff do for a trip (PLAN-16 section 3.13). Each act asks for its permission first and writes an entry
/// into the audit log. A trip that nobody knows is <c>common.not_found</c>, and a state that does not allow the
/// act is <c>trips.invalid_transition</c>.
/// </summary>
public interface IStaffTrips
{
    /// <summary>Cancels a trip that has not started. It needs <c>perm.trips.trip.cancel</c>.</summary>
    /// <param name="actor">Who cancels.</param>
    /// <param name="tripId">The trip.</param>
    /// <param name="reason">One of the reasons of the administration.</param>
    /// <param name="text">1 to 200 characters with <see cref="CancellationReason.AdminOther"/>. With another reason it is not kept.</param>
    /// <param name="cancellationToken">Ends the act.</param>
    Task CancelAsync(Actor actor, Guid tripId, CancellationReason reason, string? text, CancellationToken cancellationToken);

    /// <summary>Ends a ride for its driver, whose phone is gone. It needs <c>perm.trips.trip.assist</c>.</summary>
    /// <param name="actor">Who helps.</param>
    /// <param name="tripId">The trip.</param>
    /// <param name="reason">Why the driver does not do it, 1 to 200 characters.</param>
    /// <param name="cancellationToken">Ends the act.</param>
    Task EndAsync(Actor actor, Guid tripId, string reason, CancellationToken cancellationToken);

    /// <summary>Confirms the cash for a driver. It needs <c>perm.trips.trip.assist</c>.</summary>
    /// <param name="actor">Who helps.</param>
    /// <param name="tripId">The trip.</param>
    /// <param name="cash">What the driver received, with the rules of the driver's own confirmation.</param>
    /// <param name="reason">Why the driver does not do it, 1 to 200 characters.</param>
    /// <param name="cancellationToken">Ends the act.</param>
    Task ConfirmCashAsync(Actor actor, Guid tripId, ReceivedCash cash, string reason, CancellationToken cancellationToken);
}

/// <summary>The cash that a driver received. It is no record, because it may hold a text about a person.</summary>
/// <param name="amount">Not below zero and not above the final fare, in its currency.</param>
/// <param name="lowerAmountReason">1 to 200 characters when the amount is below the final fare. Otherwise it is not kept.</param>
public sealed class ReceivedCash(Money amount, string? lowerAmountReason = null)
{
    public Money Amount { get; } = amount;

    public string? LowerAmountReason { get; } = lowerAmountReason;
}
