using Taxi.Modules.Identity.Domain;

namespace Taxi.Modules.Identity.Application.Staff;

/// <summary>
/// The accounts and the roles of staff. A step that needs an account and its credentials locks the
/// account first, so that two steps never wait for each other.
/// </summary>
internal interface IStaffStore
{
    /// <summary>All accounts with their roles, for reading only.</summary>
    Task<IReadOnlyList<StaffMember>> ListAsync(CancellationToken cancellationToken);

    /// <summary>One account with its roles, for reading only.</summary>
    Task<StaffMember?> FindAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>An account with its roles, locked until the end of the step.</summary>
    Task<StaffAccount?> LockAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The credentials of an account, locked until the end of the step.</summary>
    Task<StaffCredentials> LockCredentialsAsync(Guid accountId, CancellationToken cancellationToken);

    /// <summary>The account with this user name, or null. The name is in the form of <see cref="StaffUserName.Key"/>.</summary>
    Task<Guid?> FindIdAsync(string userNameKey, CancellationToken cancellationToken);

    /// <summary>Whether somebody else than this account is an administrator who can sign in.</summary>
    Task<bool> HasAnotherAdministratorAsync(Guid accountId, CancellationToken cancellationToken);

    /// <summary>All roles. A step may change them.</summary>
    Task<IReadOnlyList<StaffRole>> RolesAsync(CancellationToken cancellationToken);

    Task<bool> IsHeldAsync(Guid roleId, CancellationToken cancellationToken);

    /// <summary>Ends every session of an account within the step.</summary>
    Task EndSessionsAsync(Guid accountId, StaffSessionEnd reason, CancellationToken cancellationToken);

    /// <summary>
    /// Notes a request of a session that is open and whose last request came after a moment. Returns the
    /// account, or null when there is no such session.
    /// </summary>
    Task<Guid?> TouchSessionAsync(Guid sessionId, DateTimeOffset after, CancellationToken cancellationToken);

    /// <summary>Those of the sessions that are open and whose last request came after a moment, with their accounts, for reading only.</summary>
    Task<IReadOnlyDictionary<Guid, StaffMember>> FindOpenAsync(
        IReadOnlyCollection<Guid> sessionIds, DateTimeOffset after, CancellationToken cancellationToken);

    /// <summary>Ends one session. Returns false when it had ended before.</summary>
    Task<bool> EndSessionAsync(Guid sessionId, StaffSessionEnd reason, CancellationToken cancellationToken);

    void Add(StaffSession session);

    void Add(StaffAccount account, StaffCredentials credentials);

    /// <summary>Raises the version of an account whose roles have changed, because the roles are rows of another table.</summary>
    void MarkChanged(StaffAccount account);

    void Add(StaffRole role);

    void Remove(StaffRole role);
}

/// <summary>An account and how its owner signs in.</summary>
internal sealed class StaffMember(StaffAccount account, StaffCredentials credentials)
{
    public StaffAccount Account { get; } = account;

    public StaffCredentials Credentials { get; } = credentials;
}
