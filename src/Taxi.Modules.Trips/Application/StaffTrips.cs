using Taxi.Shared.Staff;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Application;

/// <summary>The acts of staff (PLAN-16 section 3.13). They take the same steps as the parties of a trip.</summary>
internal sealed class StaffTrips(TripRide ride, TripCancellation cancellation) : IStaffTrips
{
    public async Task CancelAsync(Actor actor, Guid tripId, CancellationReason reason, string? text, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Trips.TripCancel);
        await cancellation.CancelAsync(PartyOf(actor), tripId, reason, text, cancellationToken, actor);
    }

    public async Task EndAsync(Actor actor, Guid tripId, string reason, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Trips.TripAssist);
        await ride.EndAsync(PartyOf(actor), tripId, cancellationToken, reason, actor);
    }

    public async Task ConfirmCashAsync(Actor actor, Guid tripId, ReceivedCash cash, string reason, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Trips.TripAssist);
        await ride.ConfirmCashAsync(PartyOf(actor), tripId, cash, cancellationToken, reason, actor);
    }

    /// <summary>The system has every permission, and it takes none of these steps: the machine refuses it.</summary>
    private static TripActor PartyOf(Actor actor) => actor.AccountId is { } account ? TripActor.Staff(account) : TripActor.System;
}
