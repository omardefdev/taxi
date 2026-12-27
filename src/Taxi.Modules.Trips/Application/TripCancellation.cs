using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Application;

/// <summary>What ends a trip before the ride, and the report that comes before it (PLAN-16 sections 3.11 and 3.12).</summary>
internal sealed class TripCancellation(TripSteps steps, TimeProvider clock)
{
    /// <summary>
    /// A rider and staff end the trip. A driver only gives it back: it goes on without him, and he is no party of
    /// it any more.
    /// </summary>
    /// <param name="actor">Who cancels.</param>
    /// <param name="tripId">The trip.</param>
    /// <param name="reason">One of the reasons of this kind of actor.</param>
    /// <param name="text">The words of the actor, when the reason needs them.</param>
    /// <param name="cancellationToken">Ends the step.</param>
    /// <param name="staff">For staff: who acts, for the audit log.</param>
    public Task CancelAsync(
        TripActor actor, Guid tripId, CancellationReason reason, string? text, CancellationToken cancellationToken, Actor? staff = null)
    {
        var now = clock.GetUtcNow();
        return steps.TakeAsync(
            tripId,
            actor.Kind == TripActorKind.Driver
                ? new GiveBackAct { Actor = actor, At = now, Reason = reason, Text = text }
                : new CancelAct { Actor = actor, At = now, Reason = reason, Text = text },
            cancellationToken,
            staff);
    }

    /// <summary>The rider does not come. Staff call the rider then, and the trip waits as it is (<c>Q-04</c>).</summary>
    public Task<Trip> ReportNoShowAsync(TripActor driver, Guid tripId, CancellationToken cancellationToken) =>
        steps.TakeAsync(tripId, new ReportNoShowAct { Actor = driver, At = clock.GetUtcNow() }, cancellationToken);
}
