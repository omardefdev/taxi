using System.Globalization;
using System.Text;

namespace Taxi.Modules.Identity.Domain;

/// <summary>
/// The part of a name that the other party of a trip sees (PLAN-20 section 3.6). It is the first word. The second one
/// belongs to it after a word that is half a name, such as «عبد» or <c>Abu</c>, and when it is «الدين» or «الله».
/// </summary>
internal static class FirstName
{
    // As Simplify leaves them: without marks, and with one form of the letter Alif.
    private static readonly string[] Halves = ["عبد", "ابو", "ام", "abd", "abdul", "abdel", "abu"];
    private static readonly string[] Ends = ["الدين", "الله"];

    /// <summary>The first name as the person wrote it.</summary>
    /// <param name="name">A name with one space between two words, as <see cref="PersonName"/> keeps it.</param>
    public static string Of(string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length > 1 && (Halves.Contains(Simplify(words[0])) || Ends.Contains(Simplify(words[1])))
            ? $"{words[0]} {words[1]}"
            : words.FirstOrDefault() ?? "";
    }

    /// <summary>
    /// A word to compare: its letters alone. The marks of the vowels, the long line inside a word, the signs beside it and
    /// the joined forms of an old program do not count, and neither does the case.
    /// </summary>
    private static string Simplify(string word)
    {
        var letters = new StringBuilder();
        // FormKD parts a joined form, and a letter from its hamza and its marks. The culture of the computer changes nothing.
        foreach (var sign in word.Normalize(NormalizationForm.FormKD))
        {
            if (char.GetUnicodeCategory(sign) is not UnicodeCategory.NonSpacingMark and not UnicodeCategory.ModifierLetter && char.IsLetter(sign))
            {
                letters.Append(sign == AlifWasla ? Alif : char.ToLowerInvariant(sign));
            }
        }

        return letters.ToString();
    }

    private const char Alif = '\u0627';
    private const char AlifWasla = '\u0671';
}
