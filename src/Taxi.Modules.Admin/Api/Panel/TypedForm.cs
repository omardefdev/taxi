using System.Globalization;
using System.Text.RegularExpressions;
using Taxi.Shared.Errors;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Admin.Api.Panel;

/// <summary>
/// Reads the values of a form that are no text. It notes what cannot be read, so that the page marks it
/// beside everything else that is wrong.
/// </summary>
/// <param name="field">Gives a field as it was typed, or null.</param>
internal sealed partial class TypedForm(Func<string, string?> field)
{
    private const char ArabicDecimalSign = '\u066B';

    /// <summary>Nothing in the system is older. A year with two digits is a mistake, and so is the year 207.</summary>
    private const int FirstYear = 2000;

    private readonly Validation _unread = new();

    public string? Text(string name) => field(name);

    public bool Flag(string name) => field(name) == PanelField.On;

    /// <summary>A whole number in one of the two forms of the digits, the same under every culture.</summary>
    public int? Number(string name) => Read(name, FieldError.Malformed, NumberOf);

    /// <summary>An amount with at most two decimals, in one of the two forms of the digits, the same under every culture.</summary>
    public decimal? Amount(string name) => Read(name, FieldError.Malformed, AmountOf);

    /// <summary>A day that exists: the year, the month and the day.</summary>
    public DateOnly? Day(string name) => Read(name, FieldError.Malformed, DayOf);

    /// <summary>A time of the day, to the minute.</summary>
    public TimeOnly? Time(string name) => Read(name, FieldError.Malformed, TimeOf);

    /// <summary>The name of a value of an enumeration.</summary>
    public T? Choice<T>(string name)
        where T : struct, Enum => Read<T>(name, FieldError.UnknownValue, text => Enum.GetNames<T>().Contains(text) ? Enum.Parse<T>(text) : null);

    /// <summary>The identifier of a record that a list offers.</summary>
    public Guid? Record(string name) => Read<Guid>(name, FieldError.UnknownValue, text => Guid.TryParse(text, out var id) ? id : null);

    /// <summary>A value that the caller reads. It notes the error when the text says nothing.</summary>
    public T? Read<T>(string name, FieldError error, Func<string, T?> read)
        where T : struct
    {
        if (PlaceName.Clean(field(name)) is not { Length: > 0 } text)
        {
            return null;
        }

        var value = read(text);
        _unread.Require(value is not null, name, error);
        return value;
    }

    /// <summary>Notes an error of a field that the caller read by itself.</summary>
    public void Note(string name, FieldError error) => _unread.Add(name, error);

    /// <summary>
    /// Refuses the form when a value could not be read. The rest is checked as well then, so that the page
    /// marks every wrong field at once. Without such a value the service behind the page checks the form.
    /// </summary>
    public void ThrowIfUnread(Action<Validation> checkTheRest)
    {
        if (_unread.Errors.Any())
        {
            checkTheRest(_unread);
            _unread.ThrowIfAny();
        }
    }

    /// <summary>
    /// A whole number, or null for another text. One that is too large for the type becomes the largest one,
    /// so it is outside every limit, and not "no number".
    /// </summary>
    internal static int? NumberOf(string text)
    {
        var typed = Digits.ToWestern(text);
        var digits = typed.StartsWith('-') ? typed[1..] : typed;
        return digits.Length == 0 || !digits.All(char.IsAsciiDigit) ? null
            : int.TryParse(typed, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number) ? number
            : typed.StartsWith('-') ? int.MinValue
            : int.MaxValue;
    }

    /// <summary>
    /// An amount, or null for another text. The decimal sign is the point or the Arabic one. A comma is
    /// refused: one reader takes it for the decimal sign, and the next one for the sign between thousands.
    /// One with too many digits for the type becomes the largest one, so it is outside every limit.
    /// </summary>
    internal static decimal? AmountOf(string text) =>
        Digits.ToWestern(text).Replace(ArabicDecimalSign, '.') is var typed && AmountForm().IsMatch(typed)
            ? decimal.TryParse(typed, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount) ? amount : decimal.MaxValue
            : null;

    /// <summary>A day, or null for another text and for a day that no calendar has.</summary>
    internal static DateOnly? DayOf(string text) => DateOnly.TryParseExact(
        Digits.ToWestern(text).Replace('/', '-'), "yyyy-M-d", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
        && day.Year >= FirstYear
            ? day
            : null;

    /// <summary>A time of the day, or null for another text.</summary>
    internal static TimeOnly? TimeOf(string text) => TimeOnly.TryParseExact(
        Digits.ToWestern(text), "H:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)
            ? time
            : null;

    [GeneratedRegex(@"\A[0-9]+(\.[0-9]{1,2})?\z", RegexOptions.CultureInvariant)]
    private static partial Regex AmountForm();
}
