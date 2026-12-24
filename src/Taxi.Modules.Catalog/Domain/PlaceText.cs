using System.Globalization;
using System.Text;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Catalog.Domain;

/// <summary>
/// The one form of a text in which names are compared: what a person typed, and the names of the places
/// (PLAN-11 section 3.10). Two spellings of a name have one form. Nobody sees it.
/// </summary>
internal static class PlaceText
{
    /// <summary>The tatweel makes a word longer on paper and has no meaning.</summary>
    private const char Tatweel = '\u0640';

    /// <summary>The words of the text, each of them letters and digits alone, with one space between two of them.</summary>
    public static string FormOf(string text)
    {
        var form = new StringBuilder(text.Length);
        foreach (var sign in Digits.ToWestern(Spelled(text).ToLowerInvariant()).EnumerateRunes())
        {
            if (Rune.IsLetterOrDigit(sign))
            {
                form.Append(sign.ToString());
            }
            else if (form.Length > 0 && form[^1] != ' ')
            {
                form.Append(' ');
            }
        }

        return form.ToString().TrimEnd();
    }

    /// <summary>
    /// The text as the search service gets it. Its index has the filter for Arabic spellings
    /// (<c>arabic_spellings</c> in <c>maps/search.json</c>), so the three rules for ا, ي and ه are right
    /// here too. The rest of the text stays, because the service has rules of its own for it.
    /// </summary>
    public static string ForMap(string text) => Spelled(text);

    /// <summary>How many letters and digits a form has.</summary>
    public static int LettersIn(string form) => form.EnumerateRunes().Count(Rune.IsLetterOrDigit);

    /// <summary>One spelling of each Arabic letter, without the marks of the vowels.</summary>
    private static string Spelled(string text)
    {
        // Half of a pair is no character, and the next step would refuse the whole text for it.
        var whole = string.Concat(text.EnumerateRunes());
        var spelled = new StringBuilder(whole.Length);
        foreach (var letter in whole.Normalize(NormalizationForm.FormKC))
        {
            if (letter != Tatweel && !IsVowelMark(letter))
            {
                spelled.Append(letter switch
                {
                    'أ' or 'إ' or 'آ' or 'ٱ' => 'ا',
                    // The second one is the yeh of a Persian keyboard.
                    'ى' or '\u06CC' => 'ي',
                    'ة' => 'ه',
                    // The kaf of a Persian keyboard.
                    '\u06A9' => 'ك',
                    _ => letter,
                });
            }
        }

        return spelled.ToString();
    }

    private static bool IsVowelMark(char letter) =>
        letter is >= '\u0600' and <= '\u06FF' && char.GetUnicodeCategory(letter) == UnicodeCategory.NonSpacingMark;
}
