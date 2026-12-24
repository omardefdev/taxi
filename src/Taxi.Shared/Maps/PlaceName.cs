using System.Buffers;
using System.Globalization;
using System.Text;

namespace Taxi.Shared.Maps;

/// <summary>A name of a place as a person reads it, from staff or from the data of the map.</summary>
public static class PlaceName
{
    /// <summary>
    /// The name without spaces around it, with one space where there were several, and without the
    /// invisible marks of the direction of a text, which come along when somebody copies a name.
    /// </summary>
    public static string Clean(string? text) => string.Join(' ', string.Concat((text ?? "").Where(sign => !IsDirectionMark(sign)))
        .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>Whether every sign is one that a line of text can show and the database can hold.</summary>
    public static bool IsPlainText(string text)
    {
        var rest = text.AsSpan();
        while (!rest.IsEmpty)
        {
            // The replacement character stands where a program lost the real one.
            if (Rune.DecodeFromUtf16(rest, out var sign, out var length) != OperationStatus.Done
                || sign == Rune.ReplacementChar
                || Rune.GetUnicodeCategory(sign) is UnicodeCategory.Control or UnicodeCategory.OtherNotAssigned or UnicodeCategory.PrivateUse)
            {
                return false;
            }

            rest = rest[length..];
        }

        return true;
    }

    private static bool IsDirectionMark(char sign) =>
        sign is '\u061C' or '\u200E' or '\u200F' or (>= '\u202A' and <= '\u202E') or (>= '\u2066' and <= '\u2069');
}
