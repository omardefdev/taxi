using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Audit;
using Taxi.Shared.Errors;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Identity.Application.Staff;

/// <summary>Manages the roles of staff (F-17, PLAN-06 section 3.2).</summary>
internal sealed class StaffRoles(IUnitOfWork work, IStaffStore store, IAuditLog audit, TimeProvider clock) : IStaffRoles
{
    public async Task<IReadOnlyList<StaffRoleView>> ListAsync(Actor actor, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Identity.StaffView, Permissions.Identity.StaffManage, Permissions.Identity.RoleManage);
        return [.. (await store.RolesAsync(cancellationToken))
            .OrderBy(role => role.Initial ?? (InitialRole)int.MaxValue)
            .ThenBy(role => role.NameEnglish, StringComparer.Ordinal)
            .Select(role => new StaffRoleView(role.Id, role.Initial?.ToString(), role.Name, role.Permissions, role.RowVersion))];
    }

    public Task<Guid> CreateAsync(Actor actor, StaffRoleForm form, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Identity.RoleManage);
        var (arabic, english, permissions) = Read(form);
        return RunAsync<Guid>(
            async () =>
            {
                CheckNames(await store.RolesAsync(cancellationToken), null, arabic, english);
                var role = new StaffRole { Id = Guid.CreateVersion7(clock.GetUtcNow()), NameArabic = arabic, NameEnglish = english };
                role.Allow(permissions);
                store.Add(role);
                audit.Record(actor, StaffAudit.Of(
                    StaffAudit.RoleCreated,
                    role,
                    AuditChange.Of("name_ar", null, arabic),
                    AuditChange.Of("name_en", null, english),
                    AuditChange.OfList("permissions", [], role.Permissions)));
                return role.Id;
            },
            cancellationToken);
    }

    public Task ChangeAsync(Actor actor, Guid id, StaffRoleForm form, long rowVersion, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Identity.RoleManage);
        var (arabic, english, permissions) = Read(form);
        return RunAsync<bool>(
            async () =>
            {
                var roles = await store.RolesAsync(cancellationToken);
                var role = Find(roles, id);
                await RefuseOwnAsync(actor, role, cancellationToken);
                if (role.RowVersion != rowVersion)
                {
                    throw new AppException(CommonErrors.VersionConflict);
                }

                if (!role.MayHold(permissions))
                {
                    throw new AppException(IdentityErrors.RoleReadOnly);
                }

                CheckNames(roles, role, arabic, english);
                Change(actor, role, arabic, english, permissions);
                return true;
            },
            cancellationToken);
    }

    public Task DeleteAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Identity.RoleManage);
        return RunAsync<bool>(
            async () =>
            {
                var role = Find(await store.RolesAsync(cancellationToken), id);
                if (await store.IsHeldAsync(id, cancellationToken))
                {
                    throw new AppException(IdentityErrors.RoleInUse);
                }

                store.Remove(role);
                audit.Record(actor, StaffAudit.Of(
                    StaffAudit.RoleDeleted,
                    role,
                    AuditChange.Of("name_ar", role.NameArabic, null),
                    AuditChange.Of("name_en", role.NameEnglish, null),
                    AuditChange.OfList("permissions", role.Permissions, [])));
                return true;
            },
            cancellationToken);
    }

    private void Change(Actor actor, StaffRole role, string arabic, string english, List<string> permissions)
    {
        var changes = new List<AuditChange>();
        if (role.NameArabic != arabic)
        {
            changes.Add(AuditChange.Of("name_ar", role.NameArabic, arabic));
            role.NameArabic = arabic;
        }

        if (role.NameEnglish != english)
        {
            changes.Add(AuditChange.Of("name_en", role.NameEnglish, english));
            role.NameEnglish = english;
        }

        if (!role.Permissions.SequenceEqual(permissions, StringComparer.Ordinal))
        {
            changes.Add(AuditChange.OfList("permissions", role.Permissions, permissions));
            role.Allow(permissions);
        }

        if (changes.Count > 0)
        {
            audit.Record(actor, StaffAudit.Of(StaffAudit.RoleChanged, role, changes));
        }
    }

    private Task<T> RunAsync<T>(Func<Task<Outcome<T>>> step, CancellationToken cancellationToken) =>
        work.RunAsync(Turn.OfStaff, step, cancellationToken);

    /// <summary>A role that may change. <c>SystemAdmin</c> never does.</summary>
    private static StaffRole Find(IReadOnlyList<StaffRole> roles, Guid id)
    {
        var role = roles.SingleOrDefault(role => role.Id == id) ?? throw new AppException(CommonErrors.NotFound);
        return role.HoldsEverything ? throw new AppException(IdentityErrors.RoleFixed) : role;
    }

    /// <summary>
    /// Nobody gives more rights to the own role. An administrator holds every right already, so for an
    /// administrator there is nothing to refuse.
    /// </summary>
    private async Task RefuseOwnAsync(Actor actor, StaffRole role, CancellationToken cancellationToken)
    {
        if (actor.AccountId is { } id
            && await store.FindAsync(id, cancellationToken) is { } member
            && !member.Account.IsAdministrator
            && member.Account.Roles.Exists(held => held.Id == role.Id))
        {
            throw new AppException(IdentityErrors.OwnAccount);
        }
    }

    private static void CheckNames(IReadOnlyList<StaffRole> roles, StaffRole? changed, string arabic, string english)
    {
        if (roles.Any(role => role != changed
            && (string.Equals(role.NameArabic, arabic, StringComparison.OrdinalIgnoreCase)
                || string.Equals(role.NameEnglish, english, StringComparison.OrdinalIgnoreCase))))
        {
            throw new AppException(IdentityErrors.RoleExists);
        }
    }

    private static (string Arabic, string English, List<string> Permissions) Read(StaffRoleForm form)
    {
        var validation = new Validation();
        var arabic = TypedInput.RoleName(form.NameArabic, "nameArabic", validation);
        var english = TypedInput.RoleName(form.NameEnglish, "nameEnglish", validation);
        validation
            .Require(form.Permissions.All(permission => Permissions.All.Contains(permission, StringComparer.Ordinal)), "permissions", FieldError.UnknownValue)
            .ThrowIfAny();
        return (arabic!, english!, StaffRole.InOrder(form.Permissions));
    }
}
