using Taxi.Shared.Requests;

namespace Taxi.Shared.Staff;

/// <summary>
/// The setup of a sign-in through a setup link. The part that the account has is proved, and the part
/// that it lacks is set. Null as an answer means that the link does not work, or no longer.
/// </summary>
public interface IStaffSetup
{
    /// <summary>What the link is for. It changes nothing and tells no secret.</summary>
    Task<StaffSetup?> FindAsync(string? token, CancellationToken cancellationToken);

    /// <summary>
    /// The first form. Fails with <c>common.validation_failed</c> when the new password breaks a rule.
    /// </summary>
    Task<StaffSetupAnswer?> BeginAsync(string? token, StaffSetupForm form, CancellationToken cancellationToken);

    /// <summary>The second form: one code shows that the authenticator app works.</summary>
    /// <param name="token">The token of the link.</param>
    /// <param name="proof">What the first form gave.</param>
    /// <param name="code">The code of the app.</param>
    /// <param name="language">The language of the page, which the account keeps.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    Task<StaffSetupAnswer?> FinishAsync(
        string? token, StaffProof proof, string? code, Language language, CancellationToken cancellationToken);
}

/// <summary>What an open setup link is for.</summary>
/// <param name="UserName">The user name, which the owner types from now on.</param>
/// <param name="LacksPassword">Whether the owner sets a password. Otherwise the present one is proved.</param>
/// <param name="LacksSecondStep">Whether the owner sets up the second step. Otherwise it is proved.</param>
public sealed record StaffSetup(string UserName, bool LacksPassword, bool LacksSecondStep);

/// <summary>What the owner typed into the first form. It is no record, because it has a password.</summary>
public sealed class StaffSetupForm
{
    /// <summary>The new password, or the present one when the account has one.</summary>
    public string? Password { get; init; }

    /// <summary>The new password a second time.</summary>
    public string? PasswordAgain { get; init; }

    /// <summary>A code of the second step, when the account has one.</summary>
    public string? Code { get; init; }

    /// <summary>The language of the page, which the account keeps.</summary>
    public Language Language { get; init; }
}

/// <summary>Where the setup is after a form. It is no record, because it has secrets.</summary>
public sealed class StaffSetupAnswer
{
    public required StaffSetupState State { get; init; }

    /// <summary>For <see cref="StaffSetupState.AppNeeded"/>: goes with the second form.</summary>
    public StaffProof? Proof { get; init; }

    /// <summary>For <see cref="StaffSetupState.AppNeeded"/>: the secret of the second step, as a person types it.</summary>
    public string? Secret { get; init; }

    /// <summary>The same as the address <c>otpauth://</c> that an authenticator app reads from a picture.</summary>
    public string? SecretAddress { get; init; }

    /// <summary>For <see cref="StaffSetupState.Done"/>: the new recovery codes. This is the only time that they can be read.</summary>
    public IReadOnlyList<string> RecoveryCodes { get; init; } = [];
}

public enum StaffSetupState
{
    /// <summary>The proof was wrong, or the account is locked. The answer does not say which.</summary>
    Refused,

    /// <summary>The owner puts the secret into the authenticator app and types one code of it.</summary>
    AppNeeded,

    /// <summary>The account can sign in, and the link has ended.</summary>
    Done,
}
