using Taxi.Shared.Errors;

namespace Taxi.Shared.Staff;

/// <summary>
/// The roles of staff. Whoever may see or manage the accounts or the roles can read them, and every
/// change needs <c>perm.identity.role.manage</c>. Every change is in the audit log with its actor.
/// </summary>
public interface IStaffRoles
{
    /// <summary>All roles, the initial ones first.</summary>
    Task<IReadOnlyList<StaffRoleView>> ListAsync(Actor actor, CancellationToken cancellationToken);

    /// <summary>Fails with <c>common.validation_failed</c> or <c>identity.role_exists</c>.</summary>
    Task<Guid> CreateAsync(Actor actor, StaffRoleForm form, CancellationToken cancellationToken);

    /// <summary>
    /// Changes the names and the permissions. <c>SystemAdmin</c> never changes, <c>Auditor</c> only
    /// reads, and nobody changes a role that the own rights come from.
    /// </summary>
    /// <param name="actor">Who changes it.</param>
    /// <param name="id">The role.</param>
    /// <param name="form">The names and the permissions from now on.</param>
    /// <param name="rowVersion">The version of the role that the actor saw.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    Task ChangeAsync(Actor actor, Guid id, StaffRoleForm form, long rowVersion, CancellationToken cancellationToken);

    /// <summary>Fails with <c>identity.role_in_use</c> while an account holds the role.</summary>
    Task DeleteAsync(Actor actor, Guid id, CancellationToken cancellationToken);
}

/// <param name="NameArabic">The name in Arabic.</param>
/// <param name="NameEnglish">The name in English.</param>
/// <param name="Permissions">Names of <see cref="Staff.Permissions"/>.</param>
public sealed record StaffRoleForm(string? NameArabic, string? NameEnglish, IReadOnlyList<string> Permissions);

/// <param name="Id">The role.</param>
/// <param name="Initial">For the roles of docs/spec/04-roles-permissions.md: the name there, for example <c>Accountant</c>.</param>
/// <param name="Name">The name in both languages.</param>
/// <param name="Permissions">What it allows. For <c>SystemAdmin</c> this is everything.</param>
/// <param name="RowVersion">The version for a change.</param>
public sealed record StaffRoleView(
    Guid Id, string? Initial, LocalizedText Name, IReadOnlyList<string> Permissions, long RowVersion);
