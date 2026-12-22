using System.Text.RegularExpressions;
using Taxi.IntegrationTests.Support;
using Taxi.Shared;
using Taxi.Shared.Errors;

namespace Taxi.IntegrationTests.Errors;

/// <summary>The codes of the server against the table of docs/spec/02-conventions.md section 5.</summary>
public partial class ErrorCodeTests
{
    [Fact]
    public void The_common_codes_are_exactly_those_of_the_conventions()
    {
        var table = Table().Where(row => row.Code.StartsWith("common.", StringComparison.Ordinal));

        Assert.Equal(
            table.OrderBy(row => row.Code, StringComparer.Ordinal),
            ErrorCodes.Common.Select(error => (error.Status, error.Code)).OrderBy(row => row.Code, StringComparer.Ordinal));
    }

    [Fact]
    public void Every_code_of_a_module_is_in_the_conventions_with_its_status()
    {
        Assert.Empty(ErrorCodes.All.Select(error => (error.Status, error.Code)).Except(Table()));
    }

    [Fact]
    public void Every_code_is_declared_once_and_has_its_form()
    {
        string[] owners = ["common", .. ModuleNames.All.Select(name => name.ToLowerInvariant())];

        Assert.All(ErrorCodes.All, error => Assert.Matches(CodeForm(), error.Code));
        Assert.All(ErrorCodes.All, error => Assert.Contains(error.Code.Split('.')[0], owners));
        Assert.Equal(ErrorCodes.All.Count, ErrorCodes.All.Select(error => error.Code).Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Every_code_has_both_texts_in_both_languages()
    {
        Assert.All(ErrorCodes.All, error => Assert.All([error.Title, error.Detail], text =>
        {
            Assert.Matches(ArabicLetters(), text.Arabic);
            Assert.DoesNotMatch(ArabicLetters(), text.English);
            Assert.Matches(LatinLetters(), text.English);
        }));
    }

    [Theory]
    [InlineData("", "text")]
    [InlineData("نص", " ")]
    public void A_text_without_one_of_the_languages_cannot_be_made(string arabic, string english)
    {
        Assert.Throws<ArgumentException>(() => new LocalizedText(arabic, english));
    }

    private static List<(int Status, string Code)> Table() =>
        [.. TableRow().Matches(Repository.Read("docs/spec/02-conventions.md"))
            .Select(row => (int.Parse(row.Groups[1].ValueSpan, System.Globalization.CultureInfo.InvariantCulture), row.Groups[2].Value))];

    [GeneratedRegex(@"^\| (\d{3}) \| `([a-z_.]+)` \| \S", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex TableRow();

    [GeneratedRegex(@"\A[a-z]+\.[a-z]+(_[a-z]+)*\z", RegexOptions.CultureInvariant)]
    private static partial Regex CodeForm();

    [GeneratedRegex(@"\p{IsArabic}{2}", RegexOptions.CultureInvariant)]
    private static partial Regex ArabicLetters();

    [GeneratedRegex("[A-Za-z]{2}", RegexOptions.CultureInvariant)]
    private static partial Regex LatinLetters();
}
