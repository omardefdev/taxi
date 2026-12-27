using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Application;

/// <summary>
/// The one way in which a trip takes a step (docs/spec/05-trip-lifecycle.md): in one transaction the trip is
/// read, <see cref="Trip.Take"/> checks and changes it, and the change is saved with its trip event, its event
/// for the other modules, its message for the apps, and for staff its entry in the audit log.
/// </summary>
internal sealed class TripSteps(ITripStore store, TripNews news)
{
    // Only a note changes a trip without its state. A trip gets two of them once, and the one of a silent driver comes
    // and goes with minutes in between.
    private const int MostTries = 5;

    /// <summary>
    /// The trip, when this actor may take this step now. A service asks it before it asks another module for
    /// what the guard needs, so that nobody else learns of the trip, and the state is refused before the guard.
    /// </summary>
    public async Task<Trip> CheckAsync(Guid tripId, TripStep step, TripActor actor, CancellationToken cancellationToken)
    {
        var trip = await store.ReadAsync(tripId, cancellationToken) ?? throw new AppException(CommonErrors.NotFound);
        trip.Check(step, actor);
        return trip;
    }

    /// <summary>Takes a step. The trip that comes back is the one after it.</summary>
    /// <param name="tripId">The trip.</param>
    /// <param name="act">The step with what its guard needs.</param>
    /// <param name="cancellationToken">Ends the step.</param>
    /// <param name="staff">The staff member, when one acts. The audit log names the account.</param>
    public Task<Trip> TakeAsync(Guid tripId, TripAct act, CancellationToken cancellationToken, Actor? staff = null) =>
        TakeAsync(tripId, _ => Task.FromResult(act), cancellationToken, staff);

    /// <summary>Takes a step whose guard needs something of the tables of this module. It is read after the trip.</summary>
    public Task<Trip> TakeAsync(
        Guid tripId, Func<Trip, Task<TripAct>> prepare, CancellationToken cancellationToken, Actor? staff = null) =>
        store.InTransactionAsync(
            async () =>
            {
                TripState? first = null;
                for (var number = 1; number <= MostTries; number++)
                {
                    var trip = await store.LoadAsync(tripId, cancellationToken) ?? throw new AppException(CommonErrors.NotFound);
                    // Somebody else moved the trip while this step was on its way, so this one has lost.
                    if (trip.State != (first ??= trip.State))
                    {
                        break;
                    }

                    var act = await prepare(trip);
                    if (trip.Take(act) is not { } written)
                    {
                        return trip;
                    }

                    store.Add(written);
                    news.Tell(trip, act, written, staff);
                    if (await store.TrySaveAsync(cancellationToken))
                    {
                        return trip;
                    }
                }

                throw new AppException(TripErrors.InvalidTransition);
            },
            cancellationToken);
}
