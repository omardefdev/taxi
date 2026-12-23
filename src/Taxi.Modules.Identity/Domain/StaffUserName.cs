using System.Text.RegularExpressions;

namespace Taxi.Modules.Identity.Domain;

/// <summary>
/// The name with which a staff member signs in: 3 to 32 Latin letters, digits, dots, dashes and
/// underscores. Two names that differ only in the case of a letter are the same name.
/// </summary>
internal sealed partial class StaffUserName
{
    private StaffUserName(string value) => Value = value;

    /// <summary>As it was typed when the account was created.</summary>
    public string Value { get; }

    /// <summary>The form in which two names are compared.</summary>
    public string Key => Value.ToLowerInvariant();

    /// <summary>Null when the text is no user name. Spaces around it do not count.</summary>
    public static StaffUserName? Read(string? text) =>
        text?.Trim() is { } typed && Form().IsMatch(typed) ? new(typed) : null;

    [GeneratedRegex(@"\A[A-Za-z0-9._-]{3,32}\z", RegexOptions.CultureInvariant)]
    private static partial Regex Form();
}
