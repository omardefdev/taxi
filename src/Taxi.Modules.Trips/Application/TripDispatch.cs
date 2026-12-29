using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;
using Taxi.Shared.Identity;
using Taxi.Shared.Requests;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Application;

/// <summary>Answers the search for a driver, and takes its two steps (PLAN-16 section 3.8).</summary>
internal sealed class TripDispatch(
    ITripStore store, TripSteps steps, ITripCodes codes, CodeMessageSignal messages, IVehicles vehicles, IFirstNames names, TimeProvider clock)
    : ITripDispatch
{
    public async Task<TripSearch?> FindSearchAsync(Guid tripId, CancellationToken cancellationToken) =>
        await store.ReadAsync(tripId, cancellationToken) is { State: TripState.Searching } trip
            ? new()
            {
                TripId = trip.Id,
                Version = trip.RowVersion,
                Pickup = trip.Pickup,
                Dropoff = trip.Dropoff,
                PlannedMetres = trip.PlannedMetres,
                PlannedSeconds = trip.PlannedSeconds,
                EstimatedFare = trip.MoneyOf(trip.EstimatedFare),
                PaymentMethod = trip.PaymentMethod,
                ServiceTypeId = trip.ServiceTypeId,
                ServiceType = new(trip.ServiceTypeArabic, trip.ServiceTypeEnglish),
                Capacity = trip.Capacity,
                Mode = trip.DispatchMode,
                Since = trip.SearchingAt!.Value,
                DriversWhoGaveItBack = await store.ListGaveBackAsync(tripId, cancellationToken),
            }
            : null;

    public async Task<AcceptOutcome> AcceptAsync(Guid tripId, Guid driverId, Guid vehicleId, CancellationToken cancellationToken)
    {
        // Everything that somebody else knows is asked before the transaction, because the other acceptances wait for its end.
        var vehicle = await vehicles.FindAsync(vehicleId, cancellationToken);
        var name = (await names.FindAsync(AccountKind.Driver, [driverId], cancellationToken)).GetValueOrDefault(driverId);
        await codes.PrepareAsync(cancellationToken);
        try
        {
            await steps.TakeAsync(
                tripId,
                async trip => new AcceptAct
                {
                    Actor = TripActor.Driver(driverId),
                    At = clock.GetUtcNow(),
                    Vehicle = vehicle,
                    DriverFirstName = name,
                    HoldsAnotherTrip = await store.HoldsTripAsync(driverId, cancellationToken),
                    GaveItBack = (await store.ListGaveBackAsync(trip.Id, cancellationToken)).Contains(driverId),
                },
                cancellationToken);
            messages.Give();
            return AcceptOutcome.Done;
        }
        catch (AcceptRefusedException refusal)
        {
            return refusal.Outcome;
        }
        catch (AppException refusal) when (SearchesNoMore(refusal))
        {
            return AcceptOutcome.NotSearching;
        }
    }

    public async Task<EndSearchOutcome> EndSearchAsync(Guid tripId, CancellationToken cancellationToken)
    {
        try
        {
            await steps.TakeAsync(tripId, new EndSearchAct { Actor = TripActor.System, At = clock.GetUtcNow() }, cancellationToken);
            return EndSearchOutcome.Done;
        }
        catch (AppException refusal) when (SearchesNoMore(refusal))
        {
            return EndSearchOutcome.NotSearching;
        }
    }

    /// <summary>A trip that nobody knows answers like one that does not search any more.</summary>
    private static bool SearchesNoMore(AppException refusal) =>
        refusal.Error == TripErrors.InvalidTransition || refusal.Error == CommonErrors.NotFound;
}
