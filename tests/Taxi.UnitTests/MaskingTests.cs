using Taxi.Shared.Privacy;

namespace Taxi.UnitTests;

/// <summary>The examples of docs/spec/02-conventions.md section 13, and what they leave open.</summary>
public class MaskingTests
{
    [Theory]
    [InlineData("+963944123412", "+9639*****12")]
    [InlineData("+963999999912", "+9639*****12")]
    [InlineData("00963944123412", "00963*****12")]
    [InlineData("0944123", "*****")]
    [InlineData("", "*****")]
    [InlineData(null, "*****")]
    public void A_phone_number_shows_its_first_five_characters_and_its_last_two(string? phone, string expected)
    {
        Assert.Equal(expected, Masking.Phone(phone));
    }

    [Theory]
    [InlineData("Omar", "O*****")]
    [InlineData("  ليلى حداد", "ل*****")]
    [InlineData("عُمر", "عُ*****")]
    [InlineData(" ", "*****")]
    [InlineData(null, "*****")]
    public void A_name_shows_only_its_first_letter(string? name, string expected)
    {
        Assert.Equal(expected, Masking.Name(name));
    }
}
