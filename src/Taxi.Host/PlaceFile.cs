using System.Globalization;
using System.Text;
using Taxi.Shared.Errors;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;

namespace Taxi.Host;

/// <summary>
/// The file of <c>add-places</c>, as a spreadsheet program writes it: UTF-8 with or without the mark at
/// its start, and one place in a line with the Arabic name, the English name or nothing, the latitude and
/// the longitude. Between them stands a comma, a semicolon or a tab, because the program takes the one of
/// the computer. A value may stand in quotes.
/// </summary>
internal sealed class PlaceFile
{
    private const string Separators = ",;\t";
    private const int Values = 4;

    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private PlaceFile(IReadOnlyList<PlaceForm> places, IReadOnlyList<string> problems) => (Places, Problems) = (places, problems);

    /// <summary>The places. They are all right when there is no problem.</summary>
    public IReadOnlyList<PlaceForm> Places { get; }

    /// <summary>What is wrong, each with the number of its line.</summary>
    public IReadOnlyList<string> Problems { get; }

    /// <summary>Reads every line, also after a wrong one.</summary>
    public static PlaceFile Read(byte[] file)
    {
        string text;
        try
        {
            text = Utf8.GetString(file).TrimStart('\uFEFF');
        }
        catch (DecoderFallbackException)
        {
            return new([], ["The file is not in UTF-8. Save it as \"CSV UTF-8\"."]);
        }

        var places = new List<PlaceForm>();
        var problems = new List<string>();
        var lines = text.ReplaceLineEndings("\n").Split('\n');
        var separator = SeparatorOf(lines);
        for (var index = 0; index < lines.Length; index++)
        {
            // A spreadsheet can leave empty rows at its end.
            if (lines[index].All(sign => sign == separator || char.IsWhiteSpace(sign)))
            {
                continue;
            }

            var number = (index + 1).ToString(CultureInfo.InvariantCulture);
            if (Split(lines[index], separator) is not { Count: Values } values)
            {
                problems.Add($"line {number}: It needs {Values} values: the Arabic name, the English name or nothing, the latitude, the longitude.");
                continue;
            }

            if (PointOf(values[2], values[3]) is not { } point)
            {
                problems.Add($"line {number}: The latitude must be a number from -90 to 90 and the longitude one from -180 to 180, for example 33.51081.");
                continue;
            }

            var form = new PlaceForm { NameArabic = values[0], NameEnglish = values[1], Point = point };
            var validation = new Validation();
            form.Check(validation);
            problems.AddRange(validation.Errors.Select(wrong => $"line {number}, {wrong.Field}: {wrong.Error.Message.English}"));
            places.Add(form);
        }

        if (places.Count == 0 && problems.Count == 0)
        {
            problems.Add("There is no place in it.");
        }

        return new(places, problems);
    }

    /// <summary>The one that makes four values of the first place. A name can have another one in it.</summary>
    private static char SeparatorOf(string[] lines)
    {
        var first = Array.Find(lines, line => !string.IsNullOrWhiteSpace(line)) ?? "";
        return Separators.FirstOrDefault(separator => Split(first, separator)?.Count == Values, Separators[0]);
    }

    /// <summary>The values of a line, or null when a quote does not end in it.</summary>
    private static List<string>? Split(string line, char separator)
    {
        var values = new List<string>();
        var value = new StringBuilder();
        var isQuoted = false;
        for (var index = 0; index < line.Length; index++)
        {
            if (line[index] == '"' && isQuoted && index + 1 < line.Length && line[index + 1] == '"')
            {
                // Two quotes inside of quotes are one quote of the value.
                value.Append('"');
                index++;
            }
            else if (line[index] == '"')
            {
                isQuoted = !isQuoted;
            }
            else if (line[index] == separator && !isQuoted)
            {
                values.Add(value.ToString());
                value.Clear();
            }
            else
            {
                value.Append(line[index]);
            }
        }

        values.Add(value.ToString());
        return isQuoted ? null : values;
    }

    private static GeoPoint? PointOf(string latitude, string longitude) =>
        Degrees(latitude) is { } lat && Degrees(longitude) is { } lng && GeoPoint.IsLatitude(lat) && GeoPoint.IsLongitude(lng)
            ? new(lat, lng)
            : null;

    private static double? Degrees(string text) => double.TryParse(
        Digits.ToWestern(text.Trim()), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var degrees)
            ? degrees
            : null;
}
