using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Taxi.Modules.Identity.Domain;

namespace Taxi.Modules.Identity.Infrastructure;

/// <summary>
/// What ASP.NET Core Identity knows of an account. The library works on a row that the step has read
/// and locked, and the step saves it, so this store reads and writes no table. It is code of this
/// system, because the stores of the library keep the secret of the second step and the recovery codes openly.
/// </summary>
internal sealed class StaffCredentialStore(IDataProtectionProvider protection) :
    IUserPasswordStore<StaffCredentials>,
    IUserSecurityStampStore<StaffCredentials>,
    IUserAuthenticatorKeyStore<StaffCredentials>,
    IUserTwoFactorRecoveryCodeStore<StaffCredentials>
{
    private const char Between = ' ';

    public Task<string> GetUserIdAsync(StaffCredentials user, CancellationToken cancellationToken) =>
        Task.FromResult(user.AccountId.ToString());

    // The password

    public Task SetPasswordHashAsync(StaffCredentials user, string? passwordHash, CancellationToken cancellationToken)
    {
        user.PasswordHash = passwordHash;
        return Task.CompletedTask;
    }

    public Task<string?> GetPasswordHashAsync(StaffCredentials user, CancellationToken cancellationToken) =>
        Task.FromResult(user.PasswordHash);

    public Task<bool> HasPasswordAsync(StaffCredentials user, CancellationToken cancellationToken) =>
        Task.FromResult(user.PasswordHash is not null);

    // The stamp

    public Task SetSecurityStampAsync(StaffCredentials user, string stamp, CancellationToken cancellationToken)
    {
        user.SecurityStamp = stamp;
        return Task.CompletedTask;
    }

    public Task<string?> GetSecurityStampAsync(StaffCredentials user, CancellationToken cancellationToken) =>
        Task.FromResult<string?>(user.SecurityStamp);

    // The secret of the second step

    public Task SetAuthenticatorKeyAsync(StaffCredentials user, string key, CancellationToken cancellationToken)
    {
        user.AuthenticatorKey = KeysOf(user).Protect(key);
        return Task.CompletedTask;
    }

    public Task<string?> GetAuthenticatorKeyAsync(StaffCredentials user, CancellationToken cancellationToken) =>
        Task.FromResult(user.AuthenticatorKey is { } kept ? KeysOf(user).Unprotect(kept) : null);

    // The recovery codes

    public Task ReplaceCodesAsync(StaffCredentials user, IEnumerable<string> recoveryCodes, CancellationToken cancellationToken)
    {
        user.RecoveryCodes = CodesOf(user).Protect(string.Join(Between, recoveryCodes));
        return Task.CompletedTask;
    }

    public async Task<bool> RedeemCodeAsync(StaffCredentials user, string code, CancellationToken cancellationToken)
    {
        var typed = Encoding.UTF8.GetBytes(code);
        var codes = Read(user);
        string? found = null;
        // Every code is compared, so the time does not tell which one was close.
        foreach (var one in codes)
        {
            found = CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(one), typed) ? one : found;
        }

        if (found is null)
        {
            return false;
        }

        await ReplaceCodesAsync(user, codes.Where(one => one != found), cancellationToken);
        return true;
    }

    public Task<int> CountCodesAsync(StaffCredentials user, CancellationToken cancellationToken) => Task.FromResult(Read(user).Length);

    // The step reads and saves the row, and the user name belongs to the account.

    public Task<IdentityResult> UpdateAsync(StaffCredentials user, CancellationToken cancellationToken) =>
        Task.FromResult(IdentityResult.Success);

    public Task<string?> GetUserNameAsync(StaffCredentials user, CancellationToken cancellationToken) => Task.FromResult<string?>(null);

    public Task SetNormalizedUserNameAsync(StaffCredentials user, string? normalizedName, CancellationToken cancellationToken) =>
        Task.CompletedTask;

    public Task SetUserNameAsync(StaffCredentials user, string? userName, CancellationToken cancellationToken) => throw NotHere();

    public Task<string?> GetNormalizedUserNameAsync(StaffCredentials user, CancellationToken cancellationToken) => throw NotHere();

    public Task<IdentityResult> CreateAsync(StaffCredentials user, CancellationToken cancellationToken) => throw NotHere();

    public Task<IdentityResult> DeleteAsync(StaffCredentials user, CancellationToken cancellationToken) => throw NotHere();

    public Task<StaffCredentials?> FindByIdAsync(string userId, CancellationToken cancellationToken) => throw NotHere();

    public Task<StaffCredentials?> FindByNameAsync(string normalizedUserName, CancellationToken cancellationToken) => throw NotHere();

    public void Dispose()
    {
    }

    private string[] Read(StaffCredentials user) => user.RecoveryCodes is { } kept
        ? CodesOf(user).Unprotect(kept).Split(Between, StringSplitOptions.RemoveEmptyEntries)
        : [];

    // The account is part of the purpose, so a value that somebody copies into another row does not open there.
    private IDataProtector KeysOf(StaffCredentials user) =>
        protection.CreateProtector("taxi staff 1", user.AccountId.ToString("N"), "authenticator key");

    private IDataProtector CodesOf(StaffCredentials user) =>
        protection.CreateProtector("taxi staff 1", user.AccountId.ToString("N"), "recovery codes");

    private static NotSupportedException NotHere() => new("The accounts of staff are managed by StaffAccounts.");
}
