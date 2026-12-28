using Taxi.Modules.Dispatch.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Identity;
using Taxi.Shared.Maps;
using Taxi.Shared.Tracking;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Dispatch.Application;

/// <summary>A driver who may get an offer now, with his vehicle. It holds no place.</summary>
internal sealed record Candidate(RankedDriver Driver, Guid VehicleId);

/// <summary>
/// Finds who may get an offer of a trip, in the order in which they get one (PLAN-18 section 3.3). It asks each other
/// module one question for all drivers, and it changes nothing.
/// </summary>
internal sealed class Candidates(
    ISearchStore store, DriverWork work, IDriverLocator locator, IDriverVehicles owners, IVehicles vehicles, IRoutes routes)
{
    /// <summary>So many present drivers are looked at, the nearest first.</summary>
    private const int MostPresent = 500;

    public async Task<IReadOnlyList<Candidate>> FindAsync(TripSearch trip, int radiusMetres, CancellationToken cancellationToken)
    {
        var near = await locator.FindPresentAsync(trip.Pickup, radiusMetres, MostPresent, cancellationToken);
        var left = near.Select(driver => driver.DriverId).ToHashSet();
        left.ExceptWith(trip.DriversWhoGaveItBack);
        if (left.Count > 0)
        {
            left.ExceptWith(await store.ListRefusedAsync(trip.TripId, cancellationToken));
            left.ExceptWith(await store.FindWithOpenOfferAsync(left, cancellationToken));
        }

        var fitting = await FindVehiclesAsync(left, trip.ServiceTypeId, cancellationToken);
        var available = await work.FindAvailableAsync([.. fitting.Keys], cancellationToken);
        var asked = near.Where(driver => available.Contains(driver.DriverId)).Take(IRoutes.MostDepartures).ToList();
        if (asked.Count == 0)
        {
            return [];
        }

        var times = await routes.FindTravelTimesAsync([.. asked.Select(driver => driver.Place)], trip.Pickup, cancellationToken);
        var order = times.IsAvailable
            ? CandidateOrder.OnTheRoads(asked.Zip(times.FromEach, (driver, way) => (driver.DriverId, way)))
            : CandidateOrder.AsTheCrowFlies(asked.Select(driver => (driver.DriverId, driver.Metres)));
        return [.. order.Select(driver => new Candidate(driver, fitting[driver.DriverId]))];
    }

    /// <summary>Who of these drivers has a vehicle that is switched on and has the service type (C-02 BR-2).</summary>
    private async Task<Dictionary<Guid, Guid>> FindVehiclesAsync(
        IReadOnlyCollection<Guid> drivers, Guid serviceType, CancellationToken cancellationToken)
    {
        var owned = await owners.FindAsync(drivers, cancellationToken);
        var known = await vehicles.FindAsync([.. owned.Values.Distinct()], cancellationToken);
        return owned
            .Where(pair => known.GetValueOrDefault(pair.Value) is { IsActive: true } vehicle && vehicle.ServiceTypeId == serviceType)
            .ToDictionary();
    }
}
