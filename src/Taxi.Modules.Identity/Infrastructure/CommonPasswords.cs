using System.Collections.Frozen;
using Microsoft.AspNetCore.Identity;
using Taxi.Modules.Identity.Application.Staff;
using Taxi.Modules.Identity.Domain;

namespace Taxi.Modules.Identity.Infrastructure;

/// <summary>
/// Refuses a password that many people use (F-17 BR-7), without regard to case. The list is
/// CommonPasswords.txt, with its source and its licence beside it.
/// </summary>
internal sealed class CommonPasswords : IPasswordValidator<StaffCredentials>
{
    private static readonly Lazy<FrozenSet<string>> List = new(Read);

    public static bool Contains(string password) => List.Value.Contains(password.ToLowerInvariant());

    public Task<IdentityResult> ValidateAsync(UserManager<StaffCredentials> manager, StaffCredentials user, string? password) =>
        Task.FromResult(password is not null && Contains(password)
            ? IdentityResult.Failed(new IdentityError { Code = PasswordRules.TooCommon })
            : IdentityResult.Success);

    private static FrozenSet<string> Read()
    {
        using var stream = typeof(CommonPasswords).Assembly.GetManifestResourceStream("CommonPasswords.txt")!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries).ToFrozenSet(StringComparer.Ordinal);
    }
}
