using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Catalog.Domain;

/// <summary>
/// The one calculation of a fare (F-04 BR-1 to BR-3). The estimate, the sample trips of the panel and the
/// final fare use it, and nobody calculates a fare a second time.
/// </summary>
internal static class FareCalculation
{
    private const int MetresOfAKilometre = 1_000;
    private const int SecondsOfAMinute = 60;

    /// <summary>The smallest amount that the database keeps.</summary>
    private const decimal Hundredth = 0.01m;

    /// <summary>
    /// The sum of the three terms, but at least the minimum fare, rounded to the nearest multiple of the
    /// rounding unit. A half goes up.
    /// </summary>
    /// <param name="prices">The amounts of the version.</param>
    /// <param name="distanceMetres">Zero or more.</param>
    /// <param name="durationSeconds">Zero or more.</param>
    public static Fare Of(FarePrices prices, int distanceMetres, int durationSeconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(distanceMetres);
        ArgumentOutOfRangeException.ThrowIfNegative(durationSeconds);

        var (forMetres, forSeconds) = (distanceMetres * prices.PricePerKm, durationSeconds * prices.PricePerMinute);
        // A minute has no decimal fraction: 20 seconds are 0.333… of one. So the sum stays sixty times as large
        // until the one division, which leaves no rest, and nothing is rounded before the end.
        var sixtySums = (SecondsOfAMinute * (prices.FlagFall + (forMetres / MetresOfAKilometre))) + forSeconds;
        var sixtyMinimums = SecondsOfAMinute * prices.MinimumFare;
        var total = Nearest(decimal.Max(sixtySums, sixtyMinimums), SecondsOfAMinute, prices.Rounding);

        var distance = Nearest(forMetres, MetresOfAKilometre, Hundredth);
        var time = Nearest(forSeconds, SecondsOfAMinute, Hundredth);
        var parts = prices.FlagFall + distance + time;
        // The parts are rounded and the sum is not. A hundredth of difference must not make the minimum negative.
        var minimum = sixtySums < sixtyMinimums ? decimal.Max(prices.MinimumFare - parts, 0) : 0;
        return new()
        {
            Total = MoneyOf(total),
            FlagFall = MoneyOf(prices.FlagFall),
            Distance = MoneyOf(distance),
            Time = MoneyOf(time),
            Minimum = MoneyOf(minimum),
            Rounding = MoneyOf(total - parts - minimum),
        };

        Money MoneyOf(decimal amount) => new(amount, prices.Currency);
    }

    /// <summary>
    /// The multiple of a unit that is nearest to <paramref name="amount"/> divided by <paramref name="divisor"/>,
    /// and of two that are as near the larger one. The remainder is exact, and a quotient would not be: it has
    /// 28 digits, and its last one could decide.
    /// </summary>
    private static decimal Nearest(decimal amount, int divisor, decimal unit)
    {
        var twice = (2 * amount) + (divisor * unit);
        return (twice - (twice % (2 * divisor * unit))) / (2 * divisor);
    }
}
