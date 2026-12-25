using Taxi.Modules.Admin.Api.Panel;
using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;

namespace Taxi.IntegrationTests.Panel;

/// <summary>The corners of a border as a text of a form, PLAN-14 section 3.3. The pipeline runs it under both cultures.</summary>
public sealed class CornerTextTests
{
    [Theory]
    [InlineData("33.5138, 36.2765")]
    [InlineData("33.5138,36.2765")]
    [InlineData("33.5138 36.2765")]
    [InlineData("  33.5138 \t 36.2765  ")]
    [InlineData("33.5138 ، 36.2765")]
    [InlineData("33.5138،36.2765")]
    [InlineData("٣٣.٥١٣٨، ٣٦.٢٧٦٥")]
    [InlineData("۳۳.۵۱۳۸ ۳۶.۲۷۶۵")]
    [InlineData("\u200e33.5138, 36.2765\u200f")]
    [InlineData("33.513800, 036.2765")]
    public void A_corner_is_read_in_every_form(string line)
    {
        Assert.Equal([new(33.5138, 36.2765)], CornerText.Read(line, out var error));
        Assert.Null(error);
        Assert.Equal([new(1, 2), new(33.5138, 36.2765), new(-3, -4.5)], CornerText.Read($"1 2\r\n{line}\n\n-3, -4.5\r\n", out error));
        Assert.Null(error);
    }

    [Theory]
    [InlineData("33.5138")]
    [InlineData("33.5138, 36.2765, 1")]
    [InlineData("33.5138;36.2765")]
    [InlineData("33,5138, 36.2765")]
    [InlineData("33.5138000, 36.2765")]
    [InlineData("33., 36")]
    [InlineData(".5, 36")]
    [InlineData("+33.5, 36")]
    [InlineData("3.35e1, 36")]
    [InlineData("90.000001, 36")]
    [InlineData("33, -180.000001")]
    [InlineData("NaN, 36")]
    [InlineData("33.5 , , 36")]
    [InlineData("33.5138 36.2765 33.5138 36.2765")]
    public void A_line_that_is_no_corner_is_named_by_its_number(string line)
    {
        Assert.Empty(CornerText.Read($"1 2\n\n{line}\n3 4", out var error));

        Assert.Equal(FieldError.Malformed.Code, error!.Code);
        Assert.StartsWith("السطر 3 ليس نقطة.", error.Message.Arabic, StringComparison.Ordinal);
        Assert.StartsWith("Line 3 is no corner.", error.Message.English, StringComparison.Ordinal);
        // The words repeat nothing of what was typed.
        Assert.DoesNotContain(line, error.Message.English, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \r\n\t\n")]
    public void A_text_without_a_corner_is_no_error(string? text)
    {
        Assert.Empty(CornerText.Read(text, out var error));
        Assert.Null(error);
    }

    [Fact]
    public void What_is_written_is_read_as_the_same_corners()
    {
        GeoPoint[] corners = [new(33.5138, 36.2765), new(-0.000001, 180), new(90, -179.999999), new(0, 0)];

        var text = CornerText.Write(corners);

        Assert.Equal("33.513800, 36.276500\n-0.000001, 180.000000\n90.000000, -179.999999\n0.000000, 0.000000", text);
        Assert.Equal(corners, CornerText.Read(text, out _));
        Assert.Equal("", CornerText.Write([]));
    }
}
