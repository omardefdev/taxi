using System.Text;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Catalog.Domain;

/// <summary>
/// The forms in which the names and the plates of the catalog are compared. Two texts with one form are
/// the same name or the same plate. A form is stored beside its text, so the database can compare it.
/// </summary>
internal static class RecordText
{
    /// <summary>
    /// The form of a name, and of a text that somebody looks for in one. The case, the spaces, the marks of
    /// the direction, the spelling of an Arabic letter and the form of the digits do not count. Every other
    /// sign does: "VIP" and "VIP+" are two names, and a percent sign is a percent sign.
    /// </summary>
    public static string FormOf(string name) =>
        PlaceName.Clean(Digits.ToWestern(PlaceText.ForMap(PlaceName.Clean(name)).ToLowerInvariant()));

    /// <summary>
    /// The form of a text that somebody looks for in names. The database takes no text with a zero in it, and
    /// no name has one, so the sign for a broken letter stands there and nothing is found.
    /// </summary>
    public static string PartOf(string text) => FormOf(text).Replace('\0', '\uFFFD');

    /// <summary>
    /// The form of a plate: its letters and digits alone. What stands between its parts does not count, so
    /// "12-345 A" and "١٢٣٤٥a" are one plate. A text without a letter and a digit has an empty form.
    /// </summary>
    public static string PlateFormOf(string plate) => PlaceText.FormOf(plate).Replace(" ", "", StringComparison.Ordinal);

    /// <summary>
    /// The form of a plate for somebody who looks for a part of one, or null when the text has a sign that
    /// stands in no plate. Such a sign would vanish in the form, and the text would find what it does not say.
    /// </summary>
    public static string? PlatePartOf(string text) =>
        PlateFormOf(text) is { Length: > 0 } form && text.EnumerateRunes().All(IsOfAPlate) ? form : null;

    private static bool IsOfAPlate(Rune sign) => Rune.IsLetterOrDigit(sign) || Rune.IsWhiteSpace(sign) || sign.Value is '-' or '/' or '.' or '·';
}
