namespace Taxi.Shared.Primitives;

/// <summary>Digits that a person typed. Both forms mean the same, docs/spec/02-conventions.md section 4.</summary>
public static class Digits
{
    private const char FirstArabicIndic = '\u0660';
    private const char LastArabicIndic = '\u0669';
    private const char FirstExtended = '\u06F0';
    private const char LastExtended = '\u06F9';

    /// <summary>Writes the Arabic-Indic digits of a text as 0 to 9. Every other character stays.</summary>
    public static string ToWestern(string text) => string.Create(text.Length, text, (target, source) =>
    {
        for (var index = 0; index < source.Length; index++)
        {
            target[index] = source[index] switch
            {
                >= FirstArabicIndic and <= LastArabicIndic and var digit => (char)(digit - FirstArabicIndic + '0'),
                >= FirstExtended and <= LastExtended and var digit => (char)(digit - FirstExtended + '0'),
                var other => other,
            };
        }
    });
}
