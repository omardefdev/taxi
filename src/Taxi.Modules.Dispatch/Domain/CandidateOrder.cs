using Taxi.Shared.Maps;

namespace Taxi.Modules.Dispatch.Domain;

/// <summary>A driver in the order of the candidates. It holds no place.</summary>
/// <param name="DriverId">The driver.</param>
/// <param name="Rank">From 1 on.</param>
/// <param name="ArrivalSeconds">The arrival time, or null when the straight line decided.</param>
/// <param name="PickupMetres">To the pickup point: on the roads, or as the crow flies.</param>
/// <param name="Ordering">What decided.</param>
internal sealed record RankedDriver(Guid DriverId, int Rank, int? ArrivalSeconds, int PickupMetres, OfferOrdering Ordering);

/// <summary>
/// The order in which drivers get an offer (C-02 BR-3). The arrival time decides. Of two with the same one the one with
/// fewer metres on the roads is first, and then the one with the smaller identifier.
/// </summary>
internal static class CandidateOrder
{
    /// <summary>The order on the roads. A driver without a road to the pickup point is left out.</summary>
    public static IReadOnlyList<RankedDriver> OnTheRoads(IEnumerable<(Guid DriverId, TravelTime? Way)> drivers) =>
    [
        .. drivers.Where(driver => driver.Way is not null)
            .OrderBy(driver => driver.Way!.DurationSeconds).ThenBy(driver => driver.Way!.DistanceMetres).ThenBy(driver => driver.DriverId)
            .Select((driver, index) => new RankedDriver(
                driver.DriverId, index + 1, driver.Way!.DurationSeconds, driver.Way.DistanceMetres, OfferOrdering.Road)),
    ];

    /// <summary>The order while the route service is away.</summary>
    public static IReadOnlyList<RankedDriver> AsTheCrowFlies(IEnumerable<(Guid DriverId, double Metres)> drivers) =>
    [
        .. drivers.OrderBy(driver => driver.Metres).ThenBy(driver => driver.DriverId)
            .Select((driver, index) => new RankedDriver(
                driver.DriverId, index + 1, null, (int)Math.Round(driver.Metres), OfferOrdering.StraightLine)),
    ];
}
