using Taxi.Modules.Dispatch.Domain;
using Taxi.Shared.Audit;
using Taxi.Shared.Catalog;
using Taxi.Shared.Dispatch;
using Taxi.Shared.Errors;
using Taxi.Shared.Identity;
using Taxi.Shared.Maps;
using Taxi.Shared.Staff;
using Taxi.Shared.Tracking;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Dispatch.Application;

/// <summary>
/// Gives a searching trip to a driver whom a staff member chose (PLAN-18 section 3.11). The other modules are asked before
/// the transaction, and a refusal takes back everything that it had begun.
/// </summary>
internal sealed class StaffDispatch(
    ISearchStore store,
    Offers offers,
    DriverWork work,
    ITripDispatch trips,
    IDriverVehicles owners,
    IVehicles vehicles,
    IDriverPlaces places,
    IRoutes routes,
    IAuditLog audit,
    TimeProvider clock) : IStaffDispatch
{
    public async Task<Guid> OfferAsync(Actor actor, Guid tripId, Guid driverId, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Dispatch.TripAssign);
        var staff = actor.AccountId ?? throw new InvalidOperationException("Only a staff member chooses a driver.");
        var asked = clock.GetUtcNow();
        if (await trips.FindSearchAsync(tripId, cancellationToken) is not { } trip
            || await store.ReadRunningAsync(tripId, cancellationToken) is not { } read
            || trip.Version != read.TripVersion)
        {
            throw new AppException(DispatchErrors.TripNotSearching);
        }

        var vehicle = await FindVehicleAsync(trip, driverId, cancellationToken);
        var way = await FindWayAsync(trip, driverId, cancellationToken);
        return await store.InTransactionAsync(
            async () =>
            {
                await store.WaitForTurnsAsync([driverId], cancellationToken);
                var search = await store.LockAsync(read.Id, cancellationToken);
                var now = clock.GetUtcNow();
                if (!search.IsRunning || now >= search.EndsAt)
                {
                    throw new AppException(DispatchErrors.TripNotSearching);
                }

                // His own offer of this trip is among them, so nobody is in the way of the new one but another trip.
                await offers.WithdrawAsync(search, onlyOverdue: false, cancellationToken);
                await store.SaveAsync(cancellationToken);
                if (!(await store.FindReadyAsync([driverId], asked, cancellationToken)).Contains(driverId))
                {
                    throw Refusal(new("تغيّرت حالة السائق قبل لحظة.", "The state of the driver changed a moment ago."));
                }

                var offer = new TripOffer
                {
                    Id = Guid.CreateVersion7(now),
                    TripId = tripId,
                    SearchId = search.Id,
                    DriverId = driverId,
                    VehicleId = vehicle,
                    SentAt = now,
                    Deadline = search.DeadlineFrom(now),
                    ArrivalSeconds = way.ArrivalSeconds,
                    PickupMetres = way.PickupMetres,
                    Ordering = way.Ordering,
                    RadiusMetres = search.RadiusMetres,
                    StaffId = staff,
                };
                offers.Send(offer);
                search.WaitUntil(offer.Deadline);
                store.Touch(search);
                audit.Record(actor, new("dispatch.trip.offered", "trip", tripId.ToString(), AuditChange.Of("driver", null, driverId.ToString())));
                await store.SaveAsync(cancellationToken);
                return offer.Id;
            },
            cancellationToken);
    }

    /// <summary>The vehicle that he would come with. Every condition of F-16 BR-10 is asked here, and its failure has a name.</summary>
    private async Task<Guid> FindVehicleAsync(TripSearch trip, Guid driverId, CancellationToken cancellationToken)
    {
        if (trip.DriversWhoGaveItBack.Contains(driverId))
        {
            throw Refusal(new("أعاد السائق هذه الرحلة من قبل.", "The driver gave this trip back before."));
        }

        if (await work.FindObstacleAsync(driverId, cancellationToken) is { } obstacle)
        {
            throw Refusal(obstacle switch
            {
                DriverObstacle.InTrip => new("السائق في رحلة أخرى.", "The driver is in another trip."),
                DriverObstacle.Offline => new("السائق غير متصل.", "The driver is offline."),
                _ => new("لا يصل موقع السائق الآن.", "No place of the driver arrives now."),
            });
        }

        if (await store.ReadOpenOfAsync(driverId, cancellationToken) is { } open && open.TripId != trip.TripId)
        {
            throw Refusal(new("أمام السائق عرض رحلة أخرى.", "The driver has an offer of another trip."));
        }

        if (!(await owners.FindAsync([driverId], cancellationToken)).TryGetValue(driverId, out var id)
            || await vehicles.FindAsync(id, cancellationToken) is not { } vehicle)
        {
            throw Refusal(new("لا مركبة لهذا السائق.", "The driver has no vehicle."));
        }

        if (!vehicle.IsActive)
        {
            throw Refusal(new("مركبة السائق موقوفة.", "The vehicle of the driver is switched off."));
        }

        return vehicle.Seats >= trip.Capacity
            ? id
            : throw Refusal(new("مقاعد مركبة السائق لا تكفي.", "The vehicle of the driver has too few seats."));
    }

    /// <summary>How far he is, for his card. Whoever has no road all the same was chosen by a person, so the straight line tells it.</summary>
    private async Task<RankedDriver> FindWayAsync(TripSearch trip, Guid driverId, CancellationToken cancellationToken)
    {
        var place = (await places.FindLastAsync(driverId, cancellationToken))!.Place;
        var times = await routes.FindTravelTimesAsync([place], trip.Pickup, cancellationToken);
        return CandidateOrder.OnTheRoads(times.FromEach.Select(way => (driverId, way)))
            .Concat(CandidateOrder.AsTheCrowFlies([(driverId, place.MetresTo(trip.Pickup))])).First();
    }

    private static AppException Refusal(LocalizedText reason) => new(DispatchErrors.DriverNotAvailable) { Reason = reason };
}
