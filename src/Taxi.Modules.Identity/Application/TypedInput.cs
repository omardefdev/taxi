using System.Globalization;
using System.Text;
using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Identity.Application;

/// <summary>Reads what a person typed. A wrong value becomes an error of its field, and the answer is null.</summary>
internal static class TypedInput
{
    // The numbers are Syrian (F-01 BR-1). The setting only says which of them may sign in.
    private const string Country = "+963";
    private const int NationalDigits = 9;

    private const int ShortestRoleName = 2;
    private const int LongestRoleName = 60;

    /// <summary>A number that may sign in, in the form <c>+963944123456</c> or in the local form <c>0944123456</c>.</summary>
    public static PhoneNumber? Phone(string? text, string prefix, Validation validation)
    {
        var typed = Digits.ToWestern(text ?? "").Trim();
        if (typed.Length == 0)
        {
            validation.Add("phone", FieldError.Required);
            return null;
        }

        var whole = typed[0] == '0' && typed.Length == NationalDigits + 1 ? Country + typed[1..] : typed;
        if (whole.Length == Country.Length + NationalDigits
            && whole.StartsWith(prefix, StringComparison.Ordinal)
            && PhoneNumber.TryParse(whole, out var phone))
        {
            return phone;
        }

        validation.Add("phone", FieldError.Malformed);
        return null;
    }

    /// <summary>A name with 2 to 60 letters (F-01 BR-10).</summary>
    public static PersonName? Name(string? text, Validation validation)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            validation.Add("name", FieldError.Required);
            return null;
        }

        var name = PersonName.Read(text, out var letters);
        if (name is null)
        {
            validation.Add("name", FieldError.Malformed);
        }
        else if (letters is < PersonName.FewestLetters or > PersonName.MostLetters)
        {
            validation.Add("name", FieldError.OutOfRange(PersonName.FewestLetters, PersonName.MostLetters));
            return null;
        }

        return name;
    }

    /// <summary>The user name of a new staff account.</summary>
    public static StaffUserName? UserName(string? text, Validation validation)
    {
        var name = StaffUserName.Read(text);
        if (name is null)
        {
            validation.Add("userName", string.IsNullOrWhiteSpace(text) ? FieldError.Required : FieldError.Malformed);
        }

        return name;
    }

    /// <summary>The name of a role in one language: 2 to 60 characters, and nothing invisible.</summary>
    public static string? RoleName(string? text, string field, Validation validation)
    {
        var name = string.Join(' ', (text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (name.Length is < ShortestRoleName or > LongestRoleName)
        {
            validation.Add(field, name.Length == 0 ? FieldError.Required : FieldError.OutOfRange(ShortestRoleName, LongestRoleName));
            return null;
        }

        if (name.EnumerateRunes().All(sign => Rune.IsLetterOrDigit(sign) || Rune.IsPunctuation(sign) || sign.Value == ' '
            || Rune.GetUnicodeCategory(sign) == UnicodeCategory.NonSpacingMark))
        {
            return name;
        }

        validation.Add(field, FieldError.Malformed);
        return null;
    }

    /// <summary>The digits of a code. A text that can be no code costs no attempt.</summary>
    public static string? Code(string? text, Validation validation)
    {
        var typed = Digits.ToWestern(text ?? "").Trim();
        if (typed.Length is >= AuthSettings.ShortestCode and <= AuthSettings.LongestCode && typed.All(char.IsAsciiDigit))
        {
            return typed;
        }

        validation.Add("code", typed.Length == 0 ? FieldError.Required : FieldError.Malformed);
        return null;
    }
}
