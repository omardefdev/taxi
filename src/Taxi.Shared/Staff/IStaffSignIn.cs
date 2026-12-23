namespace Taxi.Shared.Staff;

/// <summary>
/// The sign-in of staff in its two steps. A refusal says nothing about its reason, and every attempt
/// is in the audit log.
/// </summary>
public interface IStaffSignIn
{
    /// <summary>
    /// The first step. Null for every refusal: an unknown user name, a wrong password, a disabled
    /// account, an account without a finished setup, and a locked account.
    /// </summary>
    Task<StaffProof?> CheckPasswordAsync(string? userName, string? password, CancellationToken cancellationToken);

    /// <summary>
    /// The second step, with a code of the authenticator app or a recovery code. Returns the new
    /// session, or null when the sign-in is refused.
    /// </summary>
    Task<Guid?> CheckCodeAsync(StaffProof proof, string? code, CancellationToken cancellationToken);

    /// <summary>Ends the session of the caller on the server.</summary>
    Task SignOutAsync(StaffCaller staff, CancellationToken cancellationToken);
}

/// <summary>
/// That somebody proved the password of an account a moment ago. The panel keeps it between two forms,
/// protected with its keys and for a short time. It opens no page. A new password makes it worthless.
/// </summary>
public sealed class StaffProof(Guid accountId, string stamp)
{
    public Guid AccountId { get; } = accountId;

    /// <summary>Changes with every new password and every new second step.</summary>
    public string Stamp { get; } = stamp;
}

/// <summary>The sessions of the panel, which the server keeps.</summary>
public interface IStaffSessions
{
    /// <summary>
    /// The staff member of a session with the rights of this moment, or null when the session has
    /// ended. The call counts as a request, so it keeps the session open.
    /// </summary>
    Task<StaffCaller?> FindAsync(Guid sessionId, CancellationToken cancellationToken);

    /// <summary>
    /// The staff members of those sessions that are still open, with the rights of this moment, all in
    /// one question. The call is no request, so it does not keep a session open.
    /// </summary>
    Task<IReadOnlyList<StaffCaller>> FindOpenAsync(IReadOnlyCollection<Guid> sessionIds, CancellationToken cancellationToken);
}
