using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Staff;
using Taxi.Shared.Tracking;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Application;

/// <summary>
/// The ride from the way to the rider to the cash (F-08, F-09, PLAN-16 sections 3.9 and 3.10). Each step asks the state first, then
/// the module that knows the fact of the guard, and takes the step at last. The state is asked again there.
/// </summary>
internal sealed class TripRide(TripSteps steps, IDriverPlaces places, ITripCodes codes, IFares fares, TimeProvider clock)
{
    /// <summary>The driver is at the pickup point. Only his newest place decides, and nothing that he says.</summary>
    public async Task<Trip> ArriveAsync(TripActor driver, Guid tripId, CancellationToken cancellationToken)
    {
        await steps.CheckAsync(tripId, TripStep.Arrive, driver, cancellationToken);
        var place = await places.FindNewestAsync(driver.AccountId!.Value, cancellationToken);
        return await steps.TakeAsync(tripId, new ArriveAct { Actor = driver, At = clock.GetUtcNow(), Place = place }, cancellationToken);
    }

    /// <summary>The rider sits in the vehicle and told the driver the code.</summary>
    public async Task<Trip> StartAsync(TripActor driver, Guid tripId, string code, CancellationToken cancellationToken)
    {
        await steps.CheckAsync(tripId, TripStep.Start, driver, cancellationToken);
        var isRight = await codes.IsCodeOfAsync(tripId, code, cancellationToken);
        return await steps.TakeAsync(tripId, new StartAct { Actor = driver, At = clock.GetUtcNow(), IsCodeRight = isRight }, cancellationToken);
    }

    /// <summary>The ride is over, and its final fare is calculated once, with the version of the estimate.</summary>
    /// <param name="actor">The driver, or a staff member who helps him.</param>
    /// <param name="tripId">The trip.</param>
    /// <param name="cancellationToken">Ends the step.</param>
    /// <param name="helpReason">For staff: why the driver does not do it.</param>
    /// <param name="staff">For staff: who acts, for the audit log.</param>
    public async Task<Trip> EndAsync(
        TripActor actor, Guid tripId, CancellationToken cancellationToken, string? helpReason = null, Actor? staff = null)
    {
        var trip = await steps.CheckAsync(tripId, TripStep.End, actor, cancellationToken);
        var now = clock.GetUtcNow();
        var fare = await fares.FindAsync(trip.FareRuleId, trip.PlannedMetres, trip.SecondsUntil(now), cancellationToken)
            ?? throw new InvalidOperationException("Nobody knows the fare rule version of a trip.");
        return await steps.TakeAsync(tripId, new EndAct { Actor = actor, At = now, Fare = fare, HelpReason = helpReason }, cancellationToken, staff);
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
