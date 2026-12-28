using Taxi.Modules.Dispatch.Domain;
using Taxi.Shared.Maps;

namespace Taxi.UnitTests;

/// <summary>In which order drivers get an offer (AC-18-g), without a server.</summary>
public sealed class CandidateOrderTests
{
    private static readonly Guid A = new("00000000-0000-0000-0000-00000000000a");
    private static readonly Guid B = new("00000000-0000-0000-0000-00000000000b");
    private static readonly Guid C = new("00000000-0000-0000-0000-00000000000c");

    /// <summary>C-02/AC-3: whoever is nearer by the straight line and later by the road comes second.</summary>
    [Fact]
    public void The_arrival_time_decides_and_not_the_way() => Assert.Equal(
        [new(B, 1, 180, 2600, OfferOrdering.Road), new(A, 2, 420, 900, OfferOrdering.Road)],
        CandidateOrder.OnTheRoads([(A, new(420, 900)), (B, new(180, 2600))]));

    [Fact]
    public void Of_two_with_one_arrival_time_the_shorter_way_is_first() => Assert.Equal(
        [new(B, 1, 180, 1100, OfferOrdering.Road), new(A, 2, 180, 1200, OfferOrdering.Road)],
        CandidateOrder.OnTheRoads([(A, new(180, 1200)), (B, new(180, 1100))]));

    [Fact]
    public void Of_two_with_one_arrival_time_and_one_way_the_smaller_identifier_is_first() => Assert.Equal(
        [A, B, C],
        CandidateOrder.OnTheRoads([(C, new(180, 1200)), (A, new(180, 1200)), (B, new(180, 1200))]).Select(driver => driver.DriverId));

    [Fact]
    public void A_driver_without_a_road_is_no_candidate_and_leaves_no_gap() => Assert.Equal(
        [new(C, 1, 60, 500, OfferOrdering.Road), new(A, 2, 180, 1200, OfferOrdering.Road)],
        CandidateOrder.OnTheRoads([(A, new TravelTime(180, 1200)), (B, null), (C, new TravelTime(60, 500))]));

    [Fact]
    public void Without_the_route_service_the_straight_line_orders_and_nobody_has_an_arrival_time() => Assert.Equal(
        [new(B, 1, null, 900, OfferOrdering.StraightLine), new(A, 2, null, 1400, OfferOrdering.StraightLine), new(C, 3, null, 1400, OfferOrdering.StraightLine)],
        CandidateOrder.AsTheCrowFlies([(C, 1400), (A, 1400), (B, 899.6)]));
}
