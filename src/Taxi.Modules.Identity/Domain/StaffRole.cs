using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Identity.Domain;

/// <summary>The roles that a new installation has, docs/spec/04-roles-permissions.md.</summary>
internal enum InitialRole
{
    SystemAdmin,
    OperationsSupervisor,
    Accountant,
    CustomerService,
    Auditor,
}

/// <summary>A name in both languages and a set of permissions.</summary>
internal sealed class StaffRole : IRowVersioned
{
    public Guid Id { get; init; }

    /// <summary>Which initial role it is, or null for a role that staff created.</summary>
    public InitialRole? Initial { get; init; }

    public required string NameArabic { get; set; }

    public required string NameEnglish { get; set; }

    /// <summary>
    /// The permissions of the row. For <see cref="InitialRole.SystemAdmin"/> it stays empty: that role
    /// holds every permission, also one that a later version adds.
    /// </summary>
    public List<string> StoredPermissions { get; private set; } = [];

    public long RowVersion { get; private set; }

    public bool HoldsEverything => Initial == InitialRole.SystemAdmin;

    public IReadOnlyList<string> Permissions => HoldsEverything ? Shared.Staff.Permissions.All : StoredPermissions;

    public LocalizedText Name => new(NameArabic, NameEnglish);

    /// <summary>Whether the role may have these permissions. An auditor reads and changes nothing.</summary>
    public bool MayHold(IEnumerable<string> permissions) =>
        Initial != InitialRole.Auditor || permissions.All(Shared.Staff.Permissions.OnlyReads);

    /// <summary>Replaces the permissions. They are kept in the order of the specification.</summary>
    public void Allow(IReadOnlyList<string> permissions)
    {
        if (HoldsEverything || !MayHold(permissions))
        {
            throw new InvalidOperationException("This role cannot have these permissions.");
        }

        StoredPermissions = InOrder(permissions);
    }

    public static List<string> InOrder(IReadOnlyList<string> permissions) =>
        [.. Shared.Staff.Permissions.All.Where(permission => permissions.Contains(permission, StringComparer.Ordinal))];
}
