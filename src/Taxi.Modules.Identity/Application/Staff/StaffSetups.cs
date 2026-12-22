using Microsoft.AspNetCore.Identity;
using Taxi.Modules.Identity.Application.Secrets;
using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Audit;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Identity.Application.Staff;

/// <summary>The setup of a sign-in through a setup link (PLAN-06 section 3.3).</summary>
internal sealed class StaffSetups(
    IUnitOfWork work,
    IStaffStore store,
    StaffChecks checks,
    UserManager<StaffCredentials> users,
    IAuditLog audit,
    TimeProvider clock) : IStaffSetup
{
    public const int RecoveryCodes = 10;

    // The name that the authenticator app shows beside the user name.
    private const string Issuer = "Taxi";

    private const int GroupOfSecret = 4;

    public async Task<StaffSetup?> FindAsync(string? token, CancellationToken cancellationToken) =>
        SetupToken.Read(token) is { } link
        && await store.FindAsync(link.AccountId, cancellationToken) is { } member
        && IsOpen(link, member.Account, member.Credentials)
            ? new(member.Account.UserName, member.Credentials.PasswordHash is null, member.Credentials.SecondStepSetAt is null)
            : null;

    public Task<StaffSetupAnswer?> BeginAsync(string? token, StaffSetupForm form, CancellationToken cancellationToken) => RunAsync(
        token,
        async (account, credentials) =>
        {
            // The part that the account has is proved before the other one is set, and both are saved together.
            // A new password that breaks a rule throws, so then nothing is saved and nothing is counted.
            var setsPassword = credentials.PasswordHash is null;
            if (setsPassword)
            {
                await PasswordRules.SetAsync(users, credentials, form.Password, form.PasswordAgain);
            }

            if (await RefusalAsync(credentials, setsPassword, form) is { } reason)
            {
                if (setsPassword)
                {
                    credentials.TakePassword();
                }

                await RefuseAsync(account, credentials, reason, cancellationToken);
                return Refused;
            }

            var owner = Actor.OwnerOf(account.Id, account.UserName);
            if (setsPassword)
            {
                audit.Record(owner, StaffAudit.Of(StaffAudit.PasswordSet, account.Id, AuditChange.Hidden("password")));
            }

            if (credentials.SecondStepSetAt is null)
            {
                if (credentials.AuthenticatorKey is null)
                {
                    await users.ResetAuthenticatorKeyAsync(credentials);
                }

                return await AskForAppAsync(account, credentials);
            }

            Complete(account, credentials, form.Language);
            return new StaffSetupAnswer { State = StaffSetupState.Done };
        },
        cancellationToken);

    public Task<StaffSetupAnswer?> FinishAsync(
        string? token, StaffProof proof, string? code, Language language, CancellationToken cancellationToken) => RunAsync(
        token,
        async (account, credentials) =>
        {
            if (proof.AccountId != account.Id || !StaffSignIn.IsOf(proof, credentials)
                || credentials.SecondStepSetAt is not null || credentials.IsLocked(clock.GetUtcNow()))
            {
                return Refused;
            }

            // The owner sees the secret, so a wrong code is a mistake of the hand or of the clock, and no attack to count.
            if (!await checks.IsAppCodeRightAsync(credentials, code))
            {
                return await AskForAppAsync(account, credentials);
            }

            credentials.SecondStepSetAt = clock.GetUtcNow();
            var codes = await users.GenerateNewTwoFactorRecoveryCodesAsync(credentials, RecoveryCodes);
            audit.Record(
                Actor.OwnerOf(account.Id, account.UserName),
                StaffAudit.Of(StaffAudit.SecondStepSet, account.Id, AuditChange.Hidden("second_step"), AuditChange.Hidden("recovery_codes")));
            Complete(account, credentials, language);
            return new StaffSetupAnswer { State = StaffSetupState.Done, RecoveryCodes = [.. codes!] };
        },
        cancellationToken);

    private static StaffSetupAnswer Refused => new() { State = StaffSetupState.Refused };

    /// <summary>Runs a form of an open link, with the account and its credentials locked.</summary>
    private Task<StaffSetupAnswer?> RunAsync(
        string? token, Func<StaffAccount, StaffCredentials, Task<StaffSetupAnswer>> step, CancellationToken cancellationToken) =>
        work.RunAsync<StaffSetupAnswer?>(
            null,
            async () =>
            {
                if (SetupToken.Read(token) is not { } link || await store.LockAsync(link.AccountId, cancellationToken) is not { } account)
                {
                    return (StaffSetupAnswer?)null;
                }

                var credentials = await store.LockCredentialsAsync(account.Id, cancellationToken);
                return IsOpen(link, account, credentials) ? await step(account, credentials) : null;
            },
            cancellationToken);

    private bool IsOpen(SetupToken link, StaffAccount account, StaffCredentials credentials) =>
        account.State == StaffState.Active && credentials.HasOpenSetupLink(clock.GetUtcNow()) && link.Is(credentials.SetupLinkHash);

    /// <summary>Why the part that the account has is not proved, or null when it is.</summary>
    private async Task<string?> RefusalAsync(StaffCredentials credentials, bool setsPassword, StaffSetupForm form)
    {
        var isRight = setsPassword || await checks.IsPasswordRightAsync(credentials, form.Password);
        if (credentials.IsLocked(clock.GetUtcNow()))
        {
            return Refusals.Locked;
        }

        return !isRight ? Refusals.WrongPassword
            : credentials.SecondStepSetAt is not null && await checks.UseCodeAsync(credentials, form.Code) is null ? Refusals.WrongCode
            : null;
    }

    private async Task RefuseAsync(
        StaffAccount account, StaffCredentials credentials, string reason, CancellationToken cancellationToken)
    {
        if (reason == Refusals.Locked)
        {
            checks.Refuse(account, reason);
        }
        else
        {
            await checks.FailAsync(account, credentials, reason, cancellationToken);
        }
    }

    private async Task<StaffSetupAnswer> AskForAppAsync(StaffAccount account, StaffCredentials credentials)
    {
        var secret = (await users.GetAuthenticatorKeyAsync(credentials))!;
        var label = $"{Issuer}:{account.UserName}";
        return new()
        {
            State = StaffSetupState.AppNeeded,
            Proof = new(account.Id, credentials.SecurityStamp),
            Secret = string.Join(' ', secret.Chunk(GroupOfSecret).Select(group => new string(group))),
            SecretAddress = $"otpauth://totp/{Uri.EscapeDataString(label)}?secret={secret}&issuer={Issuer}",
        };
    }

    /// <summary>The link has done its work, and the pages speak the language in which the owner used it.</summary>
    private void Complete(StaffAccount account, StaffCredentials credentials, Language language)
    {
        credentials.EndSetupLink();
        credentials.ForgetFailures();
        if (account.Language != language)
        {
            audit.Record(Actor.OwnerOf(account.Id, account.UserName), StaffAudit.OfLanguage(account, language));
            account.Speak(language);
        }
    }
}
