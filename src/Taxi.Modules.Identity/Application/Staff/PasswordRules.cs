using Microsoft.AspNetCore.Identity;
using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Errors;

namespace Taxi.Modules.Identity.Application.Staff;

/// <summary>
/// The rules of a new password (F-17 BR-7): its length, and that not many people use it. There is no
/// rule about capitals, digits or signs.
/// </summary>
internal static class PasswordRules
{
    public const int Shortest = 12;
    public const int Longest = 128;

    /// <summary>The code of the error that the check of the list gives to the library.</summary>
    public const string TooCommon = "PasswordTooCommon";

    private static readonly FieldError IsTooCommon = new(
        "malformed", new("كلمة المرور هذه شائعة ويسهل تخمينها. اختر كلمة أخرى.", "Many people use this password, so it is easy to guess. Choose another one."));

    private static readonly FieldError IsNotTheSame = new(
        "malformed", new("كلمتا المرور غير متطابقتين.", "The two passwords are not the same."));

    public static void Apply(PasswordOptions options)
    {
        options.RequiredLength = Shortest;
        options.RequiredUniqueChars = 1;
        options.RequireDigit = false;
        options.RequireLowercase = false;
        options.RequireUppercase = false;
        options.RequireNonAlphanumeric = false;
    }

    /// <summary>Sets a new password, or fails with the reason at its field.</summary>
    public static async Task SetAsync(UserManager<StaffCredentials> users, StaffCredentials credentials, string? password, string? again)
    {
        var validation = new Validation();
        if (string.IsNullOrEmpty(password))
        {
            validation.Add("password", FieldError.Required);
        }
        else if (password.Length > Longest)
        {
            validation.Add("password", FieldError.OutOfRange(Shortest, Longest));
        }
        else if (password != again)
        {
            validation.Add("passwordAgain", string.IsNullOrEmpty(again) ? FieldError.Required : IsNotTheSame);
        }

        validation.ThrowIfAny();
        var result = await users.AddPasswordAsync(credentials, password!);
        foreach (var error in result.Errors)
        {
            validation.Add("password", error.Code switch
            {
                TooCommon => IsTooCommon,
                nameof(IdentityErrorDescriber.PasswordTooShort) => FieldError.OutOfRange(Shortest, Longest),
                _ => throw new InvalidOperationException($"The library refused the password with {error.Code}."),
            });
        }

        validation.ThrowIfAny();
    }
}
