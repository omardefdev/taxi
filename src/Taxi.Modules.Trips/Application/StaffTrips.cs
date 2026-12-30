using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Application;

/// <summary>
/// The acts of staff (PLAN-16 section 3.13, PLAN-20 section 3.5). The first three take the same steps as the parties of a
/// trip. The last two read and renew its code.
/// </summary>
internal sealed class StaffTrips(
    TripRide ride,
    TripCancellation cancellation,
    ITripStore store,
    ITripCodes codes,
    TripNews news,
    CodeMessageSignal messages,
    TimeProvider clock) : IStaffTrips
{
    public async Task CancelAsync(Actor actor, Guid tripId, CancellationReason reason, string? text, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Trips.TripCancel);
        await cancellation.CancelAsync(PartyOf(actor), tripId, reason, text, cancellationToken, actor);
    }

    public async Task EndAsync(Actor actor, Guid tripId, string reason, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Trips.TripAssist);
        await ride.EndAsync(PartyOf(actor), tripId, press: null, cancellationToken, reason, actor);
    }

    public async Task ConfirmCashAsync(Actor actor, Guid tripId, ReceivedCash cash, string reason, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Trips.TripAssist);
        await ride.ConfirmCashAsync(PartyOf(actor), tripId, cash, cancellationToken, reason, actor);
    }

    public async Task<StaffTripCode> OpenCodeAsync(Actor actor, Guid tripId, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Trips.TripCodeView);
        return await store.InTransactionAsync(
            async () =>
            {
                var trip = await HoldAsync(tripId, cancellationToken);
                var code = await codes.FindAsync(trip, cancellationToken);
                // Without its entry the code goes to nobody: a failure here ends the act.
                news.RecordOpenedCode(trip, code, actor);
                await store.SaveHeldAsync(cancellationToken);
                return Show(code);
            },
            cancellationToken);
    }

    public async Task<StaffTripCode> RenewCodeAsync(Actor actor, Guid tripId, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Trips.TripCodeView);
        await codes.PrepareAsync(cancellationToken);
        var made = await store.InTransactionAsync(
            async () =>
            {
                var trip = await HoldAsync(tripId, cancellationToken);
                var now = clock.GetUtcNow();
                var wasLocked = await codes.FindAsync(trip, cancellationToken) is not { AttemptsLeft: > 0 };
                trip.NoteNewCode(now);
                news.TellNewCode(trip, wasLocked, actor);
                await store.SaveHeldAsync(cancellationToken);
                return await codes.MakeAsync(trip, now, actor.AccountId, cancellationToken);
            },
            cancellationToken);
        messages.Give();
        return Show(made);
    }

    /// <summary>A trip whose code counts, held until the end of the act.</summary>
    private async Task<Trip> HoldAsync(Guid tripId, CancellationToken cancellationToken)
    {
        var trip = await store.LockAsync(tripId, cancellationToken) ?? throw new AppException(CommonErrors.NotFound);
        return trip.State.TakesCode() ? trip : throw new AppException(TripErrors.InvalidTransition);
    }

    private static StaffTripCode Show(OpenCode? code) => new()
    {
        Code = code?.Digits,
        MadeAt = code?.Row.MadeAt,
        AttemptsLeft = code?.AttemptsLeft ?? 0,
        Sms = code?.Row.Sms,
    };

    /// <summary>The system has every permission, and it takes none of these steps: the machine refuses it.</summary>
    private static TripActor PartyOf(Actor actor) => actor.AccountId is { } account ? TripActor.Staff(account) : TripActor.System;
}
