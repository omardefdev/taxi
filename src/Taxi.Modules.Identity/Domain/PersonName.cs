using System.Globalization;
using System.Text;

namespace Taxi.Modules.Identity.Domain;

/// <summary>
/// A name of a person: 2 to 60 letters in any script (F-01 BR-10). Between the letters it may have
/// spaces, points, hyphens and apostrophes, and a letter may carry marks such as the Arabic vowels.
/// </summary>
internal sealed class PersonName
{
    public const int FewestLetters = 2;
    public const int MostLetters = 60;

    // Marks and signs do not count as letters, but nobody may fill the table with them.
    private const int LongestText = 200;

    private const string Signs = " .-'’";

    private PersonName(string value) => Value = value;

    /// <summary>Without spaces around it, and with one space where the person typed several.</summary>
    public string Value { get; }

    /// <summary>Reads what a person typed. Returns null for a text with a character that no name has.</summary>
    public static PersonName? Read(string text, out int letters)
    {
        letters = 0;
        var value = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (value.Length > LongestText)
        {
            return null;
        }

        foreach (var sign in value.EnumerateRunes())
        {
            if (Rune.IsLetter(sign))
            {
                letters++;
            }
            else if (!IsMark(sign) && !Signs.Contains(sign.ToString(), StringComparison.Ordinal))
            {
                return null;
            }
        }

        return new(value);
    }

    private static bool IsMark(Rune sign) =>
        Rune.GetUnicodeCategory(sign) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;
}
