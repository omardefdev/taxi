using Taxi.Modules.Dispatch.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Trips;

namespace Taxi.UnitTests;

/// <summary>How a search grows and when it ends, without a server (PLAN-18 sections 3.4 and 3.6).</summary>
public sealed class SearchRadiusTests
{
    private static readonly DateTimeOffset Start = new(2026, 3, 2, 8, 0, 0, TimeSpan.Zero);

    /// <summary>The radius of a search from its start on, until it grows no more.</summary>
    [Theory]
    [InlineData(2, 2, 2, new[] { 2000, 4000, 8000 })]
    [InlineData(2, 1, 2, new[] { 2000 })]
    [InlineData(2, 2, 0, new[] { 2000 })]
    [InlineData(1, 4, 1, new[] { 1000, 4000 })]
    // The bound of 50 km. A step that would lead beyond it ends on it, and there is none after that.
    [InlineData(20, 2, 5, new[] { 20_000, 40_000, 50_000 })]
    [InlineData(20, 4, 5, new[] { 20_000, 50_000 })]
    [InlineData(5, 4, 5, new[] { 5000, 20_000, 50_000 })]
    public void The_radius_grows_step_by_step_and_keeps_its_bound(int initial, int factor, int widenings, int[] expected)
    {
        var search = Begin(new(initial, 15, 5, 180, widenings, factor, 600));
        var radii = new List<int> { search.RadiusMetres };
        while (search.Widen())
        {
            radii.Add(search.RadiusMetres);
        }

        Assert.Equal(expected, radii);
        Assert.Equal(expected[^1], search.RadiusMetres);
    }

    [Theory]
    [InlineData(DispatchMode.Broadcast, 5, 180)]
    [InlineData(DispatchMode.Sequential, 1, 180)]
    [InlineData(DispatchMode.Manual, 0, 600)]
    public void The_mode_says_how_many_offers_are_open_and_how_long_the_search_takes(DispatchMode mode, int slots, int seconds)
    {
        var search = Begin(new(2, 15, 5, 180, 2, 2, 600), mode);

        Assert.Equal((slots, Start.AddSeconds(seconds)), (search.Slots, search.EndsAt));
    }

    [Theory]
    [InlineData(0, 15)]
    [InlineData(165, 180)]
    [InlineData(166, 180)]
    [InlineData(179, 180)]
    public void The_deadline_of_an_offer_never_comes_after_the_end_of_its_search(int sent, int deadline) => Assert.Equal(
        Start.AddSeconds(deadline), Begin(new(2, 15, 5, 180, 2, 2, 600)).DeadlineFrom(Start.AddSeconds(sent)));

    private static Search Begin(SearchTerms terms, DispatchMode mode = DispatchMode.Broadcast) => Search.Begin(
        new()
        {
            TripId = Guid.NewGuid(),
            Version = 2,
            Pickup = new(33.05, 36.05),
            Dropoff = new(33.25, 36.05),
            PlannedMetres = 10_000,
            PlannedSeconds = 960,
            EstimatedFare = new(380, "SYP"),
            PaymentMethod = PaymentMethod.Cash,
            ServiceTypeId = Guid.NewGuid(),
            ServiceType = new("عادي", "Standard"),
            Capacity = 4,
            Mode = mode,
            Since = Start,
            DriversWhoGaveItBack = [],
        },
        terms,
        Start.AddSeconds(1));
}
