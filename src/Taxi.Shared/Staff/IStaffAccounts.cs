using Taxi.Shared.Requests;

namespace Taxi.Shared.Staff;

/// <summary>
/// The accounts of staff. Reading needs <c>perm.identity.staff.view</c>, and every change
/// <c>perm.identity.staff.manage</c>. Every change is in the audit log with its actor.
/// </summary>
public interface IStaffAccounts
{
    /// <summary>All accounts, by their user names.</summary>
    Task<IReadOnlyList<StaffAccountView>> ListAsync(Actor actor, CancellationToken cancellationToken);

    Task<StaffAccountView> GetAsync(Actor actor, Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Creates an account that cannot sign in yet, with its first setup link. Fails with
    /// <c>common.validation_failed</c> or <c>identity.staff_exists</c>.
    /// </summary>
    Task<NewStaffAccount> CreateAsync(Actor actor, StaffAccountForm form, CancellationToken cancellationToken);

    /// <summary>Changes the name and the roles. Nobody changes the own roles.</summary>
    /// <param name="actor">Who changes it.</param>
    /// <param name="id">The account.</param>
    /// <param name="name">The new name.</param>
    /// <param name="roles">All roles that the account has from now on.</param>
    /// <param name="rowVersion">The version of the account that the actor saw.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    Task ChangeAsync(
        Actor actor, Guid id, string? name, IReadOnlyList<Guid> roles, long rowVersion, CancellationToken cancellationToken);

    /// <summary>Ends the sessions of the account, and no new one begins.</summary>
    Task DisableAsync(Actor actor, Guid id, CancellationToken cancellationToken);

    Task EnableAsync(Actor actor, Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Makes a new setup link, which ends the one before it. Fails with <c>identity.setup_not_needed</c>
    /// when the account has both parts of the sign-in.
    /// </summary>
    Task<SetupLink> CreateSetupLinkAsync(Actor actor, Guid id, CancellationToken cancellationToken);

    /// <summary>Takes the password away and ends the sessions. The owner sets a new one through a new setup link.</summary>
    Task ResetPasswordAsync(Actor actor, Guid id, CancellationToken cancellationToken);

    /// <summary>Takes the second step away and ends the sessions. The owner sets it up again through a new setup link.</summary>
    Task ResetSecondStepAsync(Actor actor, Guid id, CancellationToken cancellationToken);

    /// <summary>The language of the own pages. It needs no permission.</summary>
    Task SpeakAsync(StaffCaller staff, Language language, CancellationToken cancellationToken);
}

/// <summary>A new account, as staff or the command describe it. It is no record, because it has a name.</summary>
public sealed class StaffAccountForm
{
    public string? UserName { get; init; }

    public string? Name { get; init; }

    public Language Language { get; init; }

    public IReadOnlyList<Guid> Roles { get; init; } = [];
}

/// <summary>An account as staff see it.</summary>
public sealed class StaffAccountView
{
    public required Guid Id { get; init; }

    public required string UserName { get; init; }

    public required string Name { get; init; }

    public required Language Language { get; init; }

    public required bool IsDisabled { get; init; }

    /// <summary>Whether the owner has set the password.</summary>
    public required bool HasPassword { get; init; }

    /// <summary>Whether the owner has set up the second step.</summary>
    public required bool HasSecondStep { get; init; }

    /// <summary>Until when repeated wrong attempts lock the account, or null.</summary>
    public required DateTimeOffset? LockedUntil { get; init; }

    public required IReadOnlyList<Guid> Roles { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required long RowVersion { get; init; }
}

public sealed class NewStaffAccount(Guid id, SetupLink link)
{
    public Guid Id { get; } = id;

    public SetupLink Link { get; } = link;
}

/// <summary>
/// A setup link. It is shown once, to the person who hands it over. It is no record, because whoever
/// has it can set up the account.
/// </summary>
public sealed class SetupLink(string token, DateTimeOffset endsAt)
{
    /// <summary>The last part of the address <c>/admin/setup/{token}</c>.</summary>
    public string Token { get; } = token;

    public DateTimeOffset EndsAt { get; } = endsAt;
}
