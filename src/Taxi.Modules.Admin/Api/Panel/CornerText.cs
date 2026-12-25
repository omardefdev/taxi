using System.Globalization;
using System.Text.RegularExpressions;
using Taxi.Shared.Errors;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Admin.Api.Panel;

/// <summary>
/// The corners of a border as a text of a form: one corner in a line, the latitude and then the longitude,
/// each with up to six decimals (PLAN-14 section 3.3). <c>map.mjs</c> reads and writes the same text.
/// </summary>
internal static partial class CornerText
{
    /// <summary>The name and the <c>id</c> of the field.</summary>
    public const string Field = "corners";

    public static string Write(IEnumerable<GeoPoint> corners) =>
        string.Join('\n', corners.Select(corner => string.Create(CultureInfo.InvariantCulture, $"{corner.Lat:F6}, {corner.Lng:F6}")));

    /// <summary>
    /// The corners of a text, the same under every culture. Between the two numbers stands a comma, an Arabic
    /// comma or a space, both forms of the digits are taken, and an empty line says nothing.
    /// </summary>
    /// <param name="text">What was typed.</param>
    /// <param name="error">The first line that is no corner, in words, or null. No corner comes back then.</param>
    public static IReadOnlyList<GeoPoint> Read(string? text, out FieldError? error)
    {
        var corners = new List<GeoPoint>();
        var lines = (text ?? "").ReplaceLineEndings("\n").Split('\n');
        for (var line = 0; line < lines.Length; line++)
        {
            // A copied text can bring invisible marks of its direction along.
            var typed = Digits.ToWestern(PlaceName.Clean(lines[line]));
            if (typed.Length == 0)
            {
                continue;
            }

            if (Corner().Match(typed) is not { Success: true } match
                || double.Parse(match.Groups[1].ValueSpan, CultureInfo.InvariantCulture) is var lat && !GeoPoint.IsLatitude(lat)
                || double.Parse(match.Groups[2].ValueSpan, CultureInfo.InvariantCulture) is var lng && !GeoPoint.IsLongitude(lng))
            {
                error = NoCorner(line + 1);
                return [];
            }

            corners.Add(new(lat, lng));
        }

        error = null;
        return corners;
    }

    private static FieldError NoCorner(int line) => new(FieldError.Malformed.Code, new(
        string.Create(CultureInfo.InvariantCulture, $"السطر {line} ليس نقطة. اكتب خط العرض من -90 إلى 90، ثم خط الطول من -180 إلى 180، ولكل منهما ستة أرقام عشرية على الأكثر."),
        string.Create(CultureInfo.InvariantCulture, $"Line {line} is no corner. Write the latitude from -90 to 90 and then the longitude from -180 to 180, each with at most six decimals.")));

    [GeneratedRegex(@"^(-?[0-9]{1,3}(?:\.[0-9]{1,6})?)(?: ?[,،] ?| )(-?[0-9]{1,3}(?:\.[0-9]{1,6})?)$", RegexOptions.CultureInvariant)]
    private static partial Regex Corner();
}
