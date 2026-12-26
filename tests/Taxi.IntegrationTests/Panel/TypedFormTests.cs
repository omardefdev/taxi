using System.Globalization;
using Taxi.Modules.Admin.Api.Panel;
using Taxi.Shared.Errors;

namespace Taxi.IntegrationTests.Panel;

/// <summary>An amount, a day and a time of the day in a form, PLAN-15 section 3.12. The pipeline runs it under both cultures.</summary>
public sealed class TypedFormTests
{
    [Theory]
    [InlineData("0", "0")]
    [InlineData("1500", "1500")]
    [InlineData("2.5", "2.5")]
    [InlineData("2.50", "2.50")]
    [InlineData("0100.05", "100.05")]
    [InlineData("١٢٣٫٤٥", "123.45")]
    [InlineData("۱۲۳٫۴۵", "123.45")]
    [InlineData("١٢٣.٤٥", "123.45")]
    [InlineData(" \u200f١٠٠\u200e ", "100")]
    public void An_amount_is_read_in_both_forms_of_the_digits(string text, string amount)
    {
        Assert.Equal(decimal.Parse(amount, CultureInfo.InvariantCulture), Read(text, form => form.Amount("field")));
    }

    [Theory]
    [InlineData("1.234")]
    [InlineData("1.500")]
    [InlineData("1,5")]
    [InlineData("1،5")]
    [InlineData("1٬000")]
    [InlineData("1 000")]
    [InlineData("-1")]
    [InlineData("+1")]
    [InlineData("1.")]
    [InlineData(".5")]
    [InlineData("1e3")]
    [InlineData("0x10")]
    [InlineData("1.2.3")]
    [InlineData("100 SYP")]
    [InlineData("½")]
    [InlineData("१")]
    public void An_amount_with_a_third_decimal_or_another_sign_is_refused_with_its_field(string text)
    {
        AssertRefused(text, form => form.Amount("field"));
    }

    [Fact]
    public void An_amount_that_is_too_large_for_a_number_is_outside_every_limit()
    {
        Assert.Equal(decimal.MaxValue, Read(new string('9', 60) + ".99", form => form.Amount("field")));
    }

    [Theory]
    [InlineData("2027-03-01", 2027, 3, 1)]
    [InlineData("2027/3/1", 2027, 3, 1)]
    [InlineData("٢٠٢٧-٠٣-٠١", 2027, 3, 1)]
    [InlineData("\u200f۲۰۲۷/۱۲/۳۱", 2027, 12, 31)]
    [InlineData("2028-02-29", 2028, 2, 29)]
    public void A_day_is_read_in_both_forms_of_the_digits(string text, int year, int month, int day)
    {
        Assert.Equal(new DateOnly(year, month, day), Read(text, form => form.Day("field")));
    }

    [Theory]
    [InlineData("2027-02-29")]
    [InlineData("2027-13-01")]
    [InlineData("2027-04-31")]
    [InlineData("01-03-2027")]
    [InlineData("27-03-01")]
    [InlineData("0207-03-01")]
    [InlineData("2027-03")]
    [InlineData("2027.03.01")]
    [InlineData("2027-03-01 00:00")]
    [InlineData("tomorrow")]
    public void A_day_that_does_not_exist_or_has_another_form_is_refused_with_its_field(string text)
    {
        AssertRefused(text, form => form.Day("field"));
    }

    [Theory]
    [InlineData("00:00", 0, 0)]
    [InlineData("7:05", 7, 5)]
    [InlineData("23:59", 23, 59)]
    [InlineData("١٤:٣٠", 14, 30)]
    [InlineData("۱۴:۳۰", 14, 30)]
    public void A_time_of_the_day_is_read_in_both_forms_of_the_digits(string text, int hour, int minute)
    {
        Assert.Equal(new TimeOnly(hour, minute), Read(text, form => form.Time("field")));
    }

    [Theory]
    [InlineData("24:00")]
    [InlineData("12:60")]
    [InlineData("12")]
    [InlineData("12.30")]
    [InlineData("2:30 PM")]
    [InlineData("12:30:15")]
    public void A_time_that_does_not_exist_or_has_another_form_is_refused_with_its_field(string text)
    {
        AssertRefused(text, form => form.Time("field"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  \u200f ")]
    public void An_empty_field_has_no_value_and_no_error(string? text)
    {
        Assert.Null(Read(text, form => form.Amount("field")));
        Assert.Null(Read(text, form => form.Day("field")));
        Assert.Null(Read(text, form => form.Time("field")));
    }

    /// <summary>What a field gives. A field that cannot be read throws.</summary>
    private static T? Read<T>(string? text, Func<TypedForm, T?> read)
        where T : struct
    {
        var form = new TypedForm(name => name == "field" ? text : null);
        var value = read(form);
        form.ThrowIfUnread(_ => { });
        return value;
    }

    private static void AssertRefused<T>(string text, Func<TypedForm, T?> read)
        where T : struct
    {
        var refusal = Assert.Throws<AppException>(() => Read(text, read));

        Assert.Equal([FieldError.Malformed], refusal.Fields!["field"]);
    }
}
