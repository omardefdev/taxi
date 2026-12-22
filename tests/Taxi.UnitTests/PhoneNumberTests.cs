using Taxi.Shared.Primitives;

namespace Taxi.UnitTests;

public class PhoneNumberTests
{
    [Theory]
    [InlineData("+963944123456", "+963944123456")]
    [InlineData(" +963944123456 ", "+963944123456")]
    [InlineData("+٩٦٣٩٤٤١٢٣٤٥٦", "+963944123456")]
    [InlineData("+۹۶۳۹۴۴۱۲۳۴۵۶", "+963944123456")]
    [InlineData("+14155550100", "+14155550100")]
    public void A_number_has_one_form(string text, string value)
    {
        Assert.True(PhoneNumber.TryParse(text, out var number));
        Assert.Equal(value, number.Value);
        Assert.Equal(PhoneNumber.Parse(value), number);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0944123456")]
    [InlineData("963944123456")]
    [InlineData("+0963944123456")]
    [InlineData("+963 944 123 456")]
    [InlineData("+963944123456\n+1")]
    [InlineData("+96394412345678901")]
    [InlineData("+1234567x")]
    [InlineData("+９６３９４４１２３４５６")]
    public void Another_text_is_no_number(string? text)
    {
        Assert.False(PhoneNumber.TryParse(text, out _));
    }

    [Fact]
    public void A_number_that_somebody_writes_into_a_text_is_masked_and_an_error_does_not_repeat_it()
    {
        Assert.Equal("+9639*****56", $"{PhoneNumber.Parse("+963944123456")}");
        Assert.DoesNotContain("0944123456", Assert.Throws<FormatException>(() => PhoneNumber.Parse("0944123456")).Message, StringComparison.Ordinal);
    }
}
