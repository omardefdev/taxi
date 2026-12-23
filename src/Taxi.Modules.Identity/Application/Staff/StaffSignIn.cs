using System.Security.Cryptography;
using System.Text;
using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Audit;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Identity.Application.Staff;

/// <summary>The two steps of the sign-in (PLAN-06 section 3.3) and the sign-out.</summary>
internal sealed class StaffSignIn(
    IUnitOfWork work, IStaffStore store, StaffChecks checks, IAuditLog audit, TimeProvider clock) : IStaffSignIn
{
    public Task<StaffProof?> CheckPasswordAsync(string? userName, string? password, CancellationToken cancellationToken) =>
        work.RunAsync<StaffProof?>(
            null,
            async () =>
            {
                var id = StaffUserName.Read(userName) is { } name ? await store.FindIdAsync(name.Key, cancellationToken) : null;
                if (id is null)
                {
                    await checks.IsPasswordRightAsync(null, password);
                    checks.RefuseUnknown();
                    return (StaffProof?)null;
                }

                var account = (await store.LockAsync(id.Value, cancellationToken))!;
                var credentials = await store.LockCredentialsAsync(id.Value, cancellationToken);
                // Before every other question, so that each refusal takes the same work.
                var isRight = await checks.IsPasswordRightAsync(credentials, password);
                if (WhyClosed(account, credentials) is { } reason)
                {
                    checks.Refuse(account, reason);
                    return (StaffProof?)null;
                }

                if (!isRight)
                {
                    await checks.FailAsync(account, credentials, Refusals.WrongPassword, cancellationToken);
                    return (StaffProof?)null;
                }

                return new StaffProof(account.Id, credentials.SecurityStamp);
            },
            cancellationToken);

    public Task<Guid?> CheckCodeAsync(StaffProof proof, string? code, CancellationToken cancellationToken) => work.RunAsync<Guid?>(
        null,
        async () =>
        {
            if (await store.LockAsync(proof.AccountId, cancellationToken) is not { } account)
            {
                return (Guid?)null;
            }

            var credentials = await store.LockCredentialsAsync(account.Id, cancellationToken);
            var reason = WhyClosed(account, credentials) ?? (IsOf(proof, credentials) ? null : Refusals.Outdated);
            if (reason is not null)
            {
                checks.Refuse(account, reason);
                return (Guid?)null;
            }

            if (await checks.UseCodeAsync(credentials, code) is not { } way)
            {
                await checks.FailAsync(account, credentials, Refusals.WrongCode, cancellationToken);
                return (Guid?)null;
            }

            credentials.ForgetFailures();
            var now = clock.GetUtcNow();
            var session = new StaffSession { Id = Guid.CreateVersion7(now), AccountId = account.Id, StartedAt = now, LastRequestAt = now };
            store.Add(session);
            audit.Record(
                Actor.OwnerOf(account.Id, account.UserName),
                StaffAudit.Of(StaffAudit.SignedIn, account.Id, AuditChange.Of("second_step", null, way)));
            return session.Id;
        },
        cancellationToken);

    public Task SignOutAsync(StaffCaller staff, CancellationToken cancellationToken) => work.RunAsync<bool>(
        null,
        async () =>
        {
            if (await store.EndSessionAsync(staff.SessionId, StaffSessionEnd.SignedOut, cancellationToken))
            {
                audit.Record(Actor.Of(staff), StaffAudit.Of(StaffAudit.SignedOut, staff.AccountId));
            }

            return true;
        },
        cancellationToken);

    /// <summary>Whether the password and the second step are still those of the first step.</summary>
    public static bool IsOf(StaffProof proof, StaffCredentials credentials) => CryptographicOperations.FixedTimeEquals(
        Encoding.UTF8.GetBytes(proof.Stamp), Encoding.UTF8.GetBytes(credentials.SecurityStamp));

    private string? WhyClosed(StaffAccount account, StaffCredentials credentials) =>
        account.State == StaffState.Disabled ? Refusals.Disabled
        : !credentials.IsComplete ? Refusals.SetupUnfinished
        : credentials.IsLocked(clock.GetUtcNow()) ? Refusals.Locked
        : null;
}
