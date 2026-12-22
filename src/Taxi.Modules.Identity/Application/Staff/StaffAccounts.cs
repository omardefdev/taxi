using Taxi.Modules.Identity.Application.Secrets;
using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Audit;
using Taxi.Shared.Errors;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Identity.Application.Staff;

/// <summary>Manages the accounts of staff (F-17, PLAN-06 section 3.1).</summary>
internal sealed class StaffAccounts(IUnitOfWork work, IStaffStore store, IAuditLog audit, TimeProvider clock) : IStaffAccounts
{
    /// <summary>How long a setup link works.</summary>
    public static readonly TimeSpan LinkLifetime = TimeSpan.FromHours(72);

    public async Task<IReadOnlyList<StaffAccountView>> ListAsync(Actor actor, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Identity.StaffView);
        return [.. (await store.ListAsync(cancellationToken)).Select(View)];
    }

    public async Task<StaffAccountView> GetAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Identity.StaffView);
        return View(await store.FindAsync(id, cancellationToken) ?? throw new AppException(CommonErrors.NotFound));
    }

    public Task<NewStaffAccount> CreateAsync(Actor actor, StaffAccountForm form, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Identity.StaffManage);
        var validation = new Validation();
        var userName = TypedInput.UserName(form.UserName, validation);
        var name = TypedInput.Name(form.Name, validation);
        return RunAsync<NewStaffAccount>(
            async () =>
            {
                var roles = Choose(form.Roles, await store.RolesAsync(cancellationToken), validation);
                validation.ThrowIfAny();
                if (await store.FindIdAsync(userName!.Key, cancellationToken) is not null)
                {
                    throw new AppException(IdentityErrors.StaffExists);
                }

                var account = StaffAccount.Create(userName, name!, form.Language, clock.GetUtcNow());
                account.Roles.AddRange(roles);
                var credentials = new StaffCredentials { AccountId = account.Id, SecurityStamp = StaffCredentials.NewStamp() };
                store.Add(account, credentials);
                audit.Record(actor, StaffAudit.Of(
                    StaffAudit.AccountCreated,
                    account.Id,
                    AuditChange.Of("user_name", null, account.UserName),
                    AuditChange.Of("name", null, account.Name),
                    AuditChange.OfList("roles", [], StaffAudit.NamesOf(roles))));
                return new NewStaffAccount(account.Id, Offer(actor, credentials));
            },
            cancellationToken);
    }

    public Task ChangeAsync(
        Actor actor, Guid id, string? name, IReadOnlyList<Guid> roles, long rowVersion, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Identity.StaffManage);
        var validation = new Validation();
        var newName = TypedInput.Name(name, validation);
        return RunAsync<bool>(
            async () =>
            {
                var newRoles = Choose(roles, await store.RolesAsync(cancellationToken), validation);
                validation.ThrowIfAny();
                var account = await LockAsync(id, cancellationToken);
                if (account.RowVersion != rowVersion)
                {
                    throw new AppException(CommonErrors.VersionConflict);
                }

                var changes = new List<AuditChange>();
                if (newName!.Value != account.Name)
                {
                    changes.Add(AuditChange.Of("name", account.Name, newName.Value));
                    account.Name = newName.Value;
                }

                if (!newRoles.ToHashSet().SetEquals(account.Roles))
                {
                    RefuseOwn(actor, id);
                    changes.Add(AuditChange.OfList("roles", StaffAudit.NamesOf(account.Roles), StaffAudit.NamesOf(newRoles)));
                    if (account.IsAdministrator && !newRoles.Any(role => role.HoldsEverything))
                    {
                        await KeepAnAdministratorAsync(account, cancellationToken);
                    }

                    account.Roles.Clear();
                    account.Roles.AddRange(newRoles);
                }

                if (changes.Count > 0)
                {
                    store.MarkChanged(account);
                    audit.Record(actor, StaffAudit.Of(StaffAudit.AccountChanged, id, changes));
                }

                return true;
            },
            cancellationToken);
    }

    public Task DisableAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Identity.StaffManage);
        RefuseOwn(actor, id);
        return RunAsync<bool>(
            async () =>
            {
                var account = await LockAsync(id, cancellationToken);
                if (account.State == StaffState.Disabled)
                {
                    return false;
                }

                if (account.IsAdministrator)
                {
                    await KeepAnAdministratorAsync(account, cancellationToken);
                }

                account.Disable();
                (await store.LockCredentialsAsync(id, cancellationToken)).EndSetupLink();
                await store.EndSessionsAsync(id, StaffSessionEnd.AccountDisabled, cancellationToken);
                audit.Record(actor, StaffAudit.Of(StaffAudit.AccountDisabled, id, StateChange(StaffState.Active, StaffState.Disabled)));
                return true;
            },
            cancellationToken);
    }

    public Task EnableAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Identity.StaffManage);
        return RunAsync<bool>(
            async () =>
            {
                var account = await LockAsync(id, cancellationToken);
                if (account.State == StaffState.Active)
                {
                    return false;
                }

                account.Enable();
                audit.Record(actor, StaffAudit.Of(StaffAudit.AccountEnabled, id, StateChange(StaffState.Disabled, StaffState.Active)));
                return true;
            },
            cancellationToken);
    }

    public Task<SetupLink> CreateSetupLinkAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Identity.StaffManage);
        return RunAsync<SetupLink>(
            async () =>
            {
                await LockAsync(id, cancellationToken);
                var credentials = await store.LockCredentialsAsync(id, cancellationToken);
                return credentials.IsComplete
                    ? throw new AppException(IdentityErrors.SetupNotNeeded)
                    : Offer(actor, credentials);
            },
            cancellationToken);
    }

    public Task ResetPasswordAsync(Actor actor, Guid id, CancellationToken cancellationToken) => ResetAsync(
        actor,
        id,
        credentials => credentials.PasswordHash is not null,
        credentials => credentials.TakePassword(),
        StaffSessionEnd.PasswordChanged,
        StaffAudit.Of(StaffAudit.PasswordReset, id, AuditChange.Hidden("password")),
        cancellationToken);

    public Task ResetSecondStepAsync(Actor actor, Guid id, CancellationToken cancellationToken) => ResetAsync(
        actor,
        id,
        credentials => credentials.AuthenticatorKey is not null,
        credentials => credentials.TakeSecondStep(),
        StaffSessionEnd.SecondStepChanged,
        StaffAudit.Of(StaffAudit.SecondStepReset, id, AuditChange.Hidden("second_step")),
        cancellationToken);

    public Task SpeakAsync(StaffCaller staff, Language language, CancellationToken cancellationToken) => RunAsync<bool>(
        async () =>
        {
            var account = await LockAsync(staff.AccountId, cancellationToken);
            if (account.Language != language)
            {
                audit.Record(Actor.Of(staff), StaffAudit.Of(
                    StaffAudit.AccountChanged,
                    account.Id,
                    AuditChange.Of("language", Languages.CodeOf(account.Language), Languages.CodeOf(language))));
                account.Speak(language);
            }

            return true;
        },
        cancellationToken);

    private Task<bool> ResetAsync(
        Actor actor,
        Guid id,
        Func<StaffCredentials, bool> isSet,
        Action<StaffCredentials> take,
        StaffSessionEnd reason,
        AuditRecord record,
        CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Identity.StaffManage);
        // Without a session nobody could make the new setup link, so the own access is the business of somebody else.
        RefuseOwn(actor, id);
        return RunAsync<bool>(
            async () =>
            {
                await LockAsync(id, cancellationToken);
                var credentials = await store.LockCredentialsAsync(id, cancellationToken);
                if (!isSet(credentials))
                {
                    return false;
                }

                take(credentials);
                await store.EndSessionsAsync(id, reason, cancellationToken);
                audit.Record(actor, record);
                return true;
            },
            cancellationToken);
    }

    private Task<T> RunAsync<T>(Func<Task<Outcome<T>>> step, CancellationToken cancellationToken) =>
        work.RunAsync(Turn.OfStaff, step, cancellationToken);

    private async Task<StaffAccount> LockAsync(Guid id, CancellationToken cancellationToken) =>
        await store.LockAsync(id, cancellationToken) ?? throw new AppException(CommonErrors.NotFound);

    private SetupLink Offer(Actor actor, StaffCredentials credentials)
    {
        var token = SetupToken.New(credentials.AccountId);
        var endsAt = clock.GetUtcNow() + LinkLifetime;
        credentials.Offer(token.Hash, endsAt);
        audit.Record(actor, StaffAudit.Of(StaffAudit.SetupLinkCreated, credentials.AccountId, AuditChange.Hidden("setup_link")));
        return new(token.Reveal(), endsAt);
    }

    /// <summary>Before an administrator stops being one, somebody else must be able to sign in as one.</summary>
    private async Task KeepAnAdministratorAsync(StaffAccount account, CancellationToken cancellationToken)
    {
        var canSignIn = account.State == StaffState.Active
            && (await store.LockCredentialsAsync(account.Id, cancellationToken)).IsComplete;
        if (canSignIn && !await store.HasAnotherAdministratorAsync(account.Id, cancellationToken))
        {
            throw new AppException(IdentityErrors.LastAdministrator);
        }
    }

    private static void RefuseOwn(Actor actor, Guid id)
    {
        if (actor.AccountId == id)
        {
            throw new AppException(IdentityErrors.OwnAccount);
        }
    }

    private static List<StaffRole> Choose(IReadOnlyList<Guid> ids, IReadOnlyList<StaffRole> roles, Validation validation)
    {
        var chosen = roles.Where(role => ids.Contains(role.Id)).ToList();
        validation.Require(ids.Count > 0, "roles", FieldError.Required);
        validation.Require(ids.All(id => chosen.Exists(role => role.Id == id)), "roles", FieldError.UnknownValue);
        return chosen;
    }

    private static AuditChange StateChange(StaffState before, StaffState after) =>
        AuditChange.Of("state", before.ToString(), after.ToString());

    private static StaffAccountView View(StaffMember member) => new()
    {
        Id = member.Account.Id,
        UserName = member.Account.UserName,
        Name = member.Account.Name,
        Language = member.Account.Language,
        IsDisabled = member.Account.State == StaffState.Disabled,
        HasPassword = member.Credentials.PasswordHash is not null,
        HasSecondStep = member.Credentials.SecondStepSetAt is not null,
        LockedUntil = member.Credentials.LockedUntil,
        Roles = [.. member.Account.Roles.Select(role => role.Id)],
        CreatedAt = member.Account.CreatedAt,
        RowVersion = member.Account.RowVersion,
    };
}
