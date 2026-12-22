using System.Text.Json;
using Taxi.Shared.Json;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.UnitTests;

public class PrimitiveTests
{
    public static TheoryData<decimal> WrongAmounts => [0.001m, 10_000_000_000_000_000m, -10_000_000_000_000_000m];

    [Theory]
    [MemberData(nameof(WrongAmounts))]
    public void An_amount_that_the_database_cannot_hold_is_refused(decimal amount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Money(amount, "SYP"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("SY")]
    [InlineData("syp")]
    [InlineData("SYPP")]
    [InlineData("ليرة")]
    public void A_currency_is_an_iso_code(string currency)
    {
        Assert.Throws<ArgumentException>(() => new Money(1, currency));
    }

    [Fact]
    public void Equal_amounts_are_equal_and_look_equal()
    {
        Assert.Equal(new Money(5m, "SYP"), new Money(5.00m, "SYP"));
        Assert.NotEqual(new Money(5m, "SYP"), new Money(5m, "USD"));
        Assert.Equal("5.00 SYP", new Money(5m, "SYP").ToString());
        Assert.Equal("""{"amount":"-1234567.80","currency":"SYP"}""", JsonSerializer.Serialize(new Money(-1234567.8m, "SYP"), JsonRules.Options));
    }

    [Theory]
    [InlineData(90.1, 0)]
    [InlineData(-90.1, 0)]
    [InlineData(0, 180.1)]
    [InlineData(0, -180.1)]
    [InlineData(double.NaN, 0)]
    public void A_place_outside_the_earth_is_refused(double lat, double lng)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new GeoPoint(lat, lng));
    }

    [Fact]
    public void A_place_has_six_decimals()
    {
        var place = new GeoPoint(33.51380749, -36.2765284);

        Assert.Equal((33.513807, -36.276528), (place.Lat, place.Lng));
        Assert.Equal("""{"lat":33.513807,"lng":-36.276528}""", JsonSerializer.Serialize(place, JsonRules.Options));
    }

    [Theory]
    [InlineData("1.1.9", "1.2.0")]
    [InlineData("1.9.0", "1.10.0")]
    [InlineData("1.99.99", "2.0.0")]
    [InlineData("1.0.0", "1.0.1")]
    public void An_older_version_is_smaller(string older, string newer)
    {
        Assert.True(AppVersion.TryParse(older, out var first));
        Assert.True(AppVersion.TryParse(newer, out var second));

        Assert.True(first < second && first <= second && second > first && second >= first);
        Assert.Equal([older, newer], [first.ToString(), second.ToString()]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1")]
    [InlineData("1.2")]
    [InlineData("1.2.3.4")]
    [InlineData("1.02.3")]
    [InlineData("-1.2.3")]
    [InlineData("1.2.3\n")]
    [InlineData("1.2.9999999")]
    public void Anything_else_is_no_version(string? text)
    {
        Assert.False(AppVersion.TryParse(text, out _));
    }
}
