using System.Globalization;
using Taxi.Shared.Errors;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Admin.Api.Panel;

/// <summary>
/// Reads the values of a form that are no text. It notes what cannot be read, so that the page marks it
/// beside everything else that is wrong.
/// </summary>
/// <param name="field">Gives a field as it was typed, or null.</param>
internal sealed class TypedForm(Func<string, string?> field)
{
    private readonly Validation _unread = new();

    public string? Text(string name) => field(name);

    public bool Flag(string name) => field(name) == PanelField.On;

    /// <summary>A whole number in one of the two forms of the digits, the same under every culture.</summary>
    public int? Number(string name) => Read(name, FieldError.Malformed, NumberOf);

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
}
