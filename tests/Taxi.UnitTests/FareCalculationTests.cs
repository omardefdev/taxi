using System.Globalization;
using Taxi.Modules.Catalog.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;

namespace Taxi.UnitTests;

/// <summary>The fare of a distance and a duration, PLAN-15 section 3.6. The pipeline runs it under both cultures.</summary>
public class FareCalculationTests
{
    /// <summary>The test rule of F-04: 100, 20 for a kilometre, 5 for a minute, at least 150, in steps of 10.</summary>
    private const string TestRule = "100 20 5 150 10";

    [Theory]
    [InlineData(TestRule, 10_000, 960, "380", "100 200 80 0 0")]
    [InlineData(TestRule, 1_000, 120, "150", "100 20 10 20 0")]
    [InlineData(TestRule, 10_300, 900, "380", "100 206 75 0 -1")]
    [InlineData(TestRule, 10_250, 960, "390", "100 205 80 0 5")]
    [InlineData(TestRule, 10_249, 960, "380", "100 204.98 80 0 -4.98")]
    [InlineData(TestRule, 0, 0, "150", "100 0 0 50 0")]
    [InlineData("100 20 5 155 10", 1_000, 120, "160", "100 20 10 25 5")]
    [InlineData("2.50 1.20 0.35 4 0.25", 3_700, 500, "9.75", "2.50 4.44 2.92 0 -0.11")]
    // Binary fractions make 0.4 of the first one, and 3.5 of the second one.
    [InlineData("0.10 0.70 0 0 0.10", 500, 0, "0.50", "0.10 0.35 0 0 0.05")]
    [InlineData("0.10 2.30 0 0 0.10", 1_500, 0, "3.60", "0.10 3.45 0 0 0.05")]
    // A third of a minute is no decimal fraction, and 20 seconds at 0.15 are exactly the half of 0.10.
    [InlineData("0 0 0.15 0 0.10", 0, 20, "0.10", "0 0 0.05 0 0.05")]
    // The sum is below the minimum, and its rounded parts are not.
    [InlineData("0 4.99 0 5 0.01", 1_002, 0, "5", "0 5 0 0 0")]
    // The sum is exactly the minimum.
    [InlineData("100 20 5 150 1", 1_000, 360, "150", "100 20 30 0 0")]
    public void The_fare_and_its_parts_are_exact(string rule, int metres, int seconds, string total, string parts)
    {
        var fare = FareCalculation.Of(Prices(rule), metres, seconds);

        Assert.Equal(new Money(Amount(total), "SYP"), fare.Total);
        Assert.Equal(
            parts.Split(' ').Select(part => new Money(Amount(part), "SYP")),
            [fare.FlagFall, fare.Distance, fare.Time, fare.Minimum, fare.Rounding]);
        AssertThePartsAddUp(fare);
    }

    [Theory]
    [InlineData("0.01", "3793887876366666.67")]
    [InlineData("0.07", "3793887876366666.68")]
    [InlineData("1000000", "3793887876000000.00")]
    public void The_largest_amounts_with_the_longest_route_overflow_nothing(string rounding, string total)
    {
        // 2,147,483.647 kilometres and 35,791,394.1166… minutes.
        var fare = FareCalculation.Of(Prices($"100000000 100000000 100000000 100000000 {rounding}"), int.MaxValue, int.MaxValue);

        Assert.Equal(Amount(total), fare.Total.Amount);
        Assert.Equal(0, fare.Total.Amount % Amount(rounding));
        AssertThePartsAddUp(fare);
    }

    [Fact]
    public void Every_second_and_every_metre_gives_the_nearest_multiple()
    {
        var prices = Prices("1.05 0.35 0.07 0 0.05");
        for (var step = 0; step <= 3_000; step++)
        {
            var fare = FareCalculation.Of(prices, step, step);

            // In whole units of a sixty-thousandth of a hundredth, without a fraction.
            var sum = (105L * 60_000) + (35L * step * 60) + (7L * step * 1_000);
            var steps = ((2 * sum) + (5L * 60_000)) / (2 * 5L * 60_000);
            Assert.Equal(steps * 0.05m, fare.Total.Amount);
            AssertThePartsAddUp(fare);
        }
    }

    [Fact]
    public void A_distance_and_a_duration_are_never_negative()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FareCalculation.Of(Prices(TestRule), -1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => FareCalculation.Of(Prices(TestRule), 0, -1));
    }

    private static void AssertThePartsAddUp(Fare fare)
    {
        Assert.Equal(
            fare.Total.Amount,
            fare.FlagFall.Amount + fare.Distance.Amount + fare.Time.Amount + fare.Minimum.Amount + fare.Rounding.Amount);
        Assert.True(fare.Minimum.Amount >= 0);
    }

    /// <summary>The flag-fall, the price per kilometre and per minute, the minimum fare and the rounding unit.</summary>
    private static FarePrices Prices(string rule)
    {
        var amounts = rule.Split(' ').Select(Amount).ToList();
        return new()
        {
            FlagFall = amounts[0],
            PricePerKm = amounts[1],
            PricePerMinute = amounts[2],
            MinimumFare = amounts[3],
            Rounding = amounts[4],
            Currency = "SYP",
        };
    }

    private static decimal Amount(string text) => decimal.Parse(text, CultureInfo.InvariantCulture);
}
