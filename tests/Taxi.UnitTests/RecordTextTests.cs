using Taxi.Modules.Catalog.Domain;

namespace Taxi.UnitTests;

/// <summary>What counts as the same name and as the same plate (PLAN-14 section 7, item 4).</summary>
public class RecordTextTests
{
    [Theory]
    // The case, the spaces and the marks of the direction.
    [InlineData("  Comfort \t PLUS ", "comfort plus")]
    [InlineData("\u200Fاقتصادي\u200E", "اقتصادي")]
    [InlineData("\u202Bعائلية\u202C", "عائليه")]
    // Both forms of the digits, and the spelling of the letters.
    [InlineData("خدمة ٢٤", "خدمه 24")]
    [InlineData("الأُولى", "الاولي")]
    // A sign is a sign.
    [InlineData("VIP+", "vip+")]
    [InlineData("50%_\\", "50%_\\")]
    [InlineData("", "")]
    public void A_name_has_one_form(string name, string form)
    {
        Assert.Equal(form, RecordText.FormOf(name));
        Assert.Equal(form, RecordText.FormOf(form));
    }

    [Theory]
    [InlineData("12-345 A", "12345a")]
    [InlineData("١٢٣٤٥a", "12345a")]
    [InlineData("۱۲ ۳۴۵ A", "12345a")]
    [InlineData(" 12.345/a\u200F", "12345a")]
    [InlineData("حلب ١٢٣ أ", "حلب123ا")]
    [InlineData("- / -", "")]
    public void The_signs_between_the_parts_of_a_plate_do_not_count(string plate, string form)
    {
        Assert.Equal(form, RecordText.PlateFormOf(plate));
    }

    [Theory]
    [InlineData("12-3", "123")]
    [InlineData("١٢ ٣", "123")]
    [InlineData("%", null)]
    [InlineData("12%", null)]
    [InlineData("1_3", null)]
    [InlineData("-", null)]
    public void A_sign_that_stands_in_no_plate_finds_none(string text, string? form)
    {
        Assert.Equal(form, RecordText.PlatePartOf(text));
    }
}
