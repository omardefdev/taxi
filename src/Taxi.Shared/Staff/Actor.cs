using Taxi.Shared.Errors;

namespace Taxi.Shared.Staff;

/// <summary>
/// Who does something for the administration: a staff member, or the system for a command and a job.
/// Every service behind the panel receives it, asks it for the permission, and names it in the audit log.
/// </summary>
public sealed class Actor
{
    private readonly IReadOnlySet<string>? _permissions;

    private Actor(Guid? accountId, string? userName, IReadOnlySet<string>? permissions) =>
        (AccountId, UserName, _permissions) = (accountId, userName, permissions);

    /// <summary>A command or a job. It needs no permission, because no request can become it.</summary>
    public static Actor System { get; } = new(null, null, null);

    /// <summary>Null for the system.</summary>
    public Guid? AccountId { get; }

    /// <summary>Null for the system.</summary>
    public string? UserName { get; }

    public bool IsSystem => AccountId is null;

    public static Actor Of(StaffCaller staff) => new(staff.AccountId, staff.UserName, staff.Permissions);

    /// <summary>
    /// The owner of an account who acts before there is a session, for example at a sign-in. Such an
    /// actor has no permission.
    /// </summary>
    public static Actor OwnerOf(Guid accountId, string userName) => new(accountId, userName, new HashSet<string>());

    public bool May(string permission) => IsSystem || _permissions!.Contains(permission);

    /// <summary>Fails with <c>common.permission_denied</c> when the actor has none of the permissions.</summary>
    public void Require(params ReadOnlySpan<string> anyOf)
    {
        foreach (var permission in anyOf)
        {
            if (May(permission))
            {
                return;
            }
        }

        throw new AppException(CommonErrors.PermissionDenied);
    }
}
