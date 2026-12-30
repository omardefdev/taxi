using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;
using Taxi.Shared.Settings;
using Taxi.Shared.Staff;
using Taxi.Shared.Tracking;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Application;

/// <summary>
/// The ride from the way to the rider to the cash (F-08, F-09, PLAN-16 sections 3.9 and 3.10). Each step asks the state first, then
/// the module that knows the fact of the guard, and takes the step at last. The state is asked again there.
/// </summary>
internal sealed class TripRide(
    ITripStore store, TripSteps steps, IDriverPlaces places, ITripCodes codes, TripNews news, IDriverTraces traces, IFares fares, ISettings settings, TimeProvider clock)
{
    /// <summary>The driver is at the pickup point. Only his newest place decides, and nothing that he says.</summary>
    public async Task<Trip> ArriveAsync(TripActor driver, Guid tripId, CancellationToken cancellationToken)
    {
        await steps.CheckAsync(tripId, TripStep.Arrive, driver, cancellationToken);
        var place = await places.FindNewestAsync(driver.AccountId!.Value, cancellationToken);
        return await steps.TakeAsync(tripId, new ArriveAct { Actor = driver, At = clock.GetUtcNow(), Place = place }, cancellationToken);
    }

    /// <summary>The rider sits in the vehicle and told the driver the code.</summary>
    /// <remarks>
    /// The refusal of a wrong code comes after the transaction, which keeps the attempt. So this step is never a part of a
    /// larger transaction.
    /// </remarks>
    public async Task<Trip> StartAsync(TripActor driver, Guid tripId, string typed, CancellationToken cancellationToken)
    {
        var (trip, verdict) = await store.InTransactionAsync(() => TypeCodeAsync(driver, tripId, typed, cancellationToken), cancellationToken);
        return verdict.Result switch
        {
            CodeResult.Right => trip,
            CodeResult.Wrong => throw new AppException(TripErrors.CodeWrong) { AttemptsLeft = verdict.AttemptsLeft },
            _ => throw new AppException(TripErrors.CodeLocked),
        };
    }

    /// <summary>
    /// Whoever types a code holds the trip meanwhile, so the codes of one moment are compared one after the other, and none
    /// of them meets a new code of staff in the middle.
    /// </summary>
    private async Task<(Trip Trip, CodeVerdict Verdict)> TypeCodeAsync(
        TripActor driver, Guid tripId, string typed, CancellationToken cancellationToken)
    {
        var trip = await store.LockAsync(tripId, cancellationToken) ?? throw new AppException(CommonErrors.NotFound);
        trip.Check(TripStep.Start, driver);
        var digits = TripCode.Read(typed, trip.CodeLength)
            ?? throw Validation.Failure("code", TripErrors.NotACodeOf(trip.CodeLength));
        var now = clock.GetUtcNow();
        var verdict = await codes.CompareAsync(trip, digits, cancellationToken);
        if (verdict.Result == CodeResult.Right)
        {
            var started = new StartAct { Actor = driver, At = now, IsCodeRight = true };
            return (await steps.TakeAsync(tripId, started, cancellationToken), verdict);
        }

        if (verdict.AttemptsLeft == 0 && trip.NoteLockedCode(now))
        {
            news.TellLockedCode(trip);
            await store.SaveHeldAsync(cancellationToken);
        }

        return (trip, verdict);
    }

    /// <summary>
    /// The ride is over, and its final fare is calculated once, with the version of the estimate, the measured metres and
    /// the seconds of the ride. No transaction is open while the measurement asks the route service.
    /// </summary>
    /// <param name="actor">The driver, or a staff member who helps him.</param>
    /// <param name="tripId">The trip.</param>
    /// <param name="press">When the driver pressed, or null: then the ride ends with the arrival of this step.</param>
    /// <param name="cancellationToken">Ends the step.</param>
    /// <param name="helpReason">For staff: why the driver does not do it.</param>
    /// <param name="staff">For staff: who acts, for the audit log.</param>
    public async Task<Trip> EndAsync(
        TripActor actor,
        Guid tripId,
        EndPress? press,
        CancellationToken cancellationToken,
        string? helpReason = null,
        Actor? staff = null)
    {
        var trip = await steps.CheckAsync(tripId, TripStep.End, actor, cancellationToken);
        var now = clock.GetUtcNow();
        var (started, ended) = (trip.StartedAt!.Value, EndPress.EndOf(press, trip.StartedAt!.Value, now));
        var distance = await traces.MeasureAsync(trip.DriverId!.Value, started, ended, cancellationToken);
        var fare = await fares.FindAsync(trip.FareRuleId, trip.MetresOf(distance), trip.SecondsUntil(ended), cancellationToken)
            ?? throw new InvalidOperationException("Nobody knows the fare rule version of a trip.");
        var act = new EndAct
        {
            Actor = actor,
            At = now,
            RideEndedAt = ended,
            Distance = distance,
            Fare = fare,
            DifferencePercent = await settings.GetAsync(TripSettings.FareDifferencePercent, cancellationToken),
            HelpReason = helpReason,
        };
        return await steps.TakeAsync(tripId, act, cancellationToken, staff);
    }

    /// <summary>The cash is in the hand of the driver, and the trip is completed. The module Payments hears of it.</summary>
    /// <param name="actor">The driver, or a staff member who helps him.</param>
    /// <param name="tripId">The trip.</param>
    /// <param name="cash">What the driver received.</param>
    /// <param name="cancellationToken">Ends the step.</param>
    /// <param name="helpReason">For staff: why the driver does not do it.</param>
    /// <param name="staff">For staff: who acts, for the audit log.</param>
    public Task<Trip> ConfirmCashAsync(
        TripActor actor, Guid tripId, ReceivedCash cash, CancellationToken cancellationToken, string? helpReason = null, Actor? staff = null) =>
        steps.TakeAsync(tripId, new CompleteAct { Actor = actor, At = clock.GetUtcNow(), Cash = cash, HelpReason = helpReason }, cancellationToken, staff);
}
