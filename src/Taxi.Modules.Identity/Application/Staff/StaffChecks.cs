using Microsoft.AspNetCore.Identity;
using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Audit;
using Taxi.Shared.Primitives;
using Taxi.Shared.Settings;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Identity.Application.Staff;

/// <summary>How a staff member proved the second step. The words of the audit log.</summary>
internal static class SecondStepWays
{
    public const string App = "authenticator_app";
    public const string RecoveryCode = "recovery_code";
}

/// <summary>Why a proof was refused. Only the audit log says it.</summary>
internal static class Refusals
{
    public const string UnknownUserName = "unknown_user_name";
    public const string Disabled = "account_disabled";
    public const string SetupUnfinished = "setup_unfinished";
    public const string Locked = "account_locked";
    public const string WrongPassword = "wrong_password";
    public const string WrongCode = "wrong_code";

    /// <summary>The password or the second step changed between the two steps.</summary>
    public const string Outdated = "first_step_outdated";
}

/// <summary>
/// A hash that belongs to nobody. A password is checked against it when there is no account, so that
/// the time of the answer does not tell which user names exist.
/// </summary>
internal sealed class DecoyPassword
{
    private readonly Lazy<string> _hash = new(
        () => new PasswordHasher<StaffCredentials>().HashPassword(new(), StaffCredentials.NewStamp()));

    public string Hash => _hash.Value;
}

/// <summary>
/// Checks the two parts of a sign-in and counts what goes wrong. The hash of the password and the
/// arithmetic of the codes are those of the library. The lock is code of this system, because the
/// library reads the clock of the computer for it. The caller holds the lock on the row.
/// </summary>
internal sealed class StaffChecks(
    UserManager<StaffCredentials> users,
    IPasswordHasher<StaffCredentials> hasher,
    DecoyPassword decoy,
    ISettings settings,
    IAuditLog audit,
    TimeProvider clock)
{
    private const int AppCodeDigits = 6;
    private const int RecoveryCodeHalf = 5;

    /// <summary>
    /// Whether the password is the one of the account. For no account, and for one without a password,
    /// it does the same work and answers no.
    /// </summary>
    public async Task<bool> IsPasswordRightAsync(StaffCredentials? credentials, string? typed)
    {
        var decoyHash = decoy.Hash;
        var password = typed is { Length: <= PasswordRules.Longest } ? typed : "";
        if (credentials?.PasswordHash is not null)
        {
            return await users.CheckPasswordAsync(credentials, password);
        }

        hasher.VerifyHashedPassword(credentials ?? new(), decoyHash, password);
        return false;
    }

    /// <summary>
    /// Checks what was typed as the second step: six digits are a code of the app, and everything else
    /// is a recovery code, which works once. Returns the way that it was, or null.
    /// </summary>
    public async Task<string?> UseCodeAsync(StaffCredentials credentials, string? typed)
    {
        var code = Tidy(typed);
        if (code.Length == AppCodeDigits && code.All(char.IsAsciiDigit))
        {
            return await IsAppCodeRightAsync(credentials, code) ? SecondStepWays.App : null;
        }

        var recoveryCode = code.Length == 2 * RecoveryCodeHalf ? code.Insert(RecoveryCodeHalf, "-") : code;
        return (await users.RedeemTwoFactorRecoveryCodeAsync(credentials, recoveryCode)).Succeeded ? SecondStepWays.RecoveryCode : null;
    }

    public Task<bool> IsAppCodeRightAsync(StaffCredentials credentials, string? typed) =>
        users.VerifyTwoFactorTokenAsync(credentials, TokenOptions.DefaultAuthenticatorProvider, Tidy(typed));

    /// <summary>Counts a wrong proof with the settings of this moment, and records it.</summary>
    public async Task FailAsync(StaffAccount account, StaffCredentials credentials, string reason, CancellationToken cancellationToken)
    {
        credentials.CountFailure(
            await settings.GetAsync(AuthSettings.StaffAttempts, cancellationToken),
            TimeSpan.FromMinutes(await settings.GetAsync(AuthSettings.StaffLockMinutes, cancellationToken)),
            clock.GetUtcNow());
        Refuse(account, reason);
    }

    /// <summary>Records a refused attempt without counting it.</summary>
    public void Refuse(StaffAccount account, string reason) => audit.Record(
        Actor.OwnerOf(account.Id, account.UserName),
        StaffAudit.Of(StaffAudit.SignInFailed, account.Id, AuditChange.Of("reason", null, reason)));

    /// <summary>
    /// Records an attempt with a user name that nobody has. What was typed is not in the entry, because
    /// it may be a password in the wrong field.
    /// </summary>
    public void RefuseUnknown() => audit.Record(
        Actor.System,
        new(StaffAudit.SignInFailed, StaffAudit.Account, StaffAudit.UnknownAccount, AuditChange.Of("reason", null, Refusals.UnknownUserName)));

    /// <summary>Digits of either kind, and letters of either case. Spaces do not count.</summary>
    private static string Tidy(string? typed) =>
        string.Concat(Digits.ToWestern(typed ?? "").Where(sign => !char.IsWhiteSpace(sign) && sign != '-')).ToUpperInvariant();
}
