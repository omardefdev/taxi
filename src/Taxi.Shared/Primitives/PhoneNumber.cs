using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using Taxi.Shared.Privacy;

namespace Taxi.Shared.Primitives;

/// <summary>
/// A phone number in its one form, E.164. Which numbers may sign in, and how a local form is
/// completed, is a rule of the module Identity.
/// </summary>
public sealed partial record PhoneNumber
{
    private PhoneNumber(string value) => Value = value;

    /// <summary>The whole number, for example <c>+963944123456</c>. It never goes into a log, a token or an event.</summary>
    public string Value { get; }

    /// <summary>Reads the form E.164, with digits of either kind. Spaces around the number do not count.</summary>
    public static bool TryParse(string? text, [NotNullWhen(true)] out PhoneNumber? number)
    {
        var western = Digits.ToWestern(text ?? "").Trim();
        number = Form().IsMatch(western) ? new(western) : null;
        return number is not null;
    }

    /// <summary>The number of a text that is known to be one, for example from the database.</summary>
    public static PhoneNumber Parse(string text) =>
        TryParse(text, out var number) ? number : throw new FormatException("The text is no phone number in the form E.164.");

    /// <summary>The masked form, so that a number that somebody writes into a log by mistake is masked.</summary>
    public override string ToString() => Masking.Phone(Value);

    [GeneratedRegex(@"\A\+[1-9][0-9]{6,14}\z", RegexOptions.CultureInvariant)]
    private static partial Regex Form();
}
