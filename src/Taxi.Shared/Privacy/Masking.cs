using System.Globalization;

namespace Taxi.Shared.Privacy;

/// <summary>
/// The only forms in which a phone number or a name of a person may stand in a log,
/// docs/spec/02-conventions.md section 13.
/// </summary>
public static class Masking
{
    // Always the same number, so that the mask does not tell the length.
    private const string Hidden = "*****";

    private const int ShownFirst = 5;
    private const int ShownLast = 2;

    /// <summary>The first five characters and the last two: <c>+9639*****12</c>. A short number is hidden completely.</summary>
    public static string Phone(string? phone) =>
        phone is null || phone.Length < ShownFirst + ShownLast + Hidden.Length
            ? Hidden
            : string.Concat(phone.AsSpan(0, ShownFirst), Hidden, phone.AsSpan(phone.Length - ShownLast));

    /// <summary>The first letter only, with the marks that belong to it.</summary>
    public static string Name(string? name)
    {
        var trimmed = name?.Trim();
        return string.IsNullOrEmpty(trimmed) ? Hidden : StringInfo.GetNextTextElement(trimmed) + Hidden;
    }
}
