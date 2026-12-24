using System.Text;
using Taxi.Shared.Primitives;

namespace Taxi.Shared.Maps;

/// <summary>
/// The line of a way as one short text: the encoded polyline with six decimals, which the route
/// service writes and the maps of the apps read. Each place is the difference from the one before.
/// </summary>
public static class RouteLine
{
    private const double Unit = 1e6;

    // Five bits of a number are one letter. A sixth bit says that more letters follow.
    private const int Bits = 5;
    private const int More = 1 << Bits;
    private const int FirstLetter = '?';

    // The largest difference of two places, 360 degrees, needs six letters.
    private const int MostLetters = 6;

    /// <summary>The line through the places.</summary>
    public static string Write(IEnumerable<GeoPoint> places)
    {
        var text = new StringBuilder();
        var (lat, lng) = (0, 0);
        foreach (var place in places)
        {
            var (nextLat, nextLng) = (UnitsOf(place.Lat), UnitsOf(place.Lng));
            WriteNumber(text, nextLat - lat);
            WriteNumber(text, nextLng - lng);
            (lat, lng) = (nextLat, nextLng);
        }

        return text.ToString();
    }

    /// <summary>The places of a line. A text that is no line fails, and the message does not repeat it.</summary>
    public static IReadOnlyList<GeoPoint> Read(string line)
    {
        var places = new List<GeoPoint>();
        var (position, lat, lng) = (0, 0, 0);
        while (position < line.Length)
        {
            lat += ReadNumber(line, ref position);
            lng += ReadNumber(line, ref position);
            if (Math.Abs(lat) > 90 * Unit || Math.Abs(lng) > 180 * Unit)
            {
                throw NoLine();
            }

            places.Add(new(lat / Unit, lng / Unit));
        }

        return places;
    }

    private static int UnitsOf(double degrees) => (int)Math.Round(degrees * Unit);

    private static void WriteNumber(StringBuilder text, int number)
    {
        // The sign goes into the last bit, so that a small negative number stays short.
        var rest = (uint)((number << 1) ^ (number >> 31));
        while (rest >= More)
        {
            text.Append((char)(FirstLetter + (More | (rest & (More - 1)))));
            rest >>= Bits;
        }

        text.Append((char)(FirstLetter + rest));
    }

    private static int ReadNumber(string line, ref int position)
    {
        var number = 0u;
        for (var letters = 0; letters < MostLetters && position < line.Length; letters++)
        {
            var part = line[position++] - FirstLetter;
            if (part is < 0 or >= 2 * More)
            {
                throw NoLine();
            }

            number |= (uint)(part & (More - 1)) << (letters * Bits);
            if (part < More)
            {
                return (int)(number >> 1) ^ -(int)(number & 1);
            }
        }

        throw NoLine();
    }

    private static FormatException NoLine() => new("The text is no line of a way.");
}
