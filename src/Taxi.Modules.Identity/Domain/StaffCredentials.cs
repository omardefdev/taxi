using System.Security.Cryptography;

namespace Taxi.Modules.Identity.Domain;

/// <summary>
/// How a staff member signs in, and how often it went wrong. The row has the hash of the password and
/// of the setup link. The secret of the second step and the recovery codes are encrypted with the keys
/// of the panel, so this table alone opens nothing.
/// </summary>
internal sealed class StaffCredentials
{
    public Guid AccountId { get; init; }

    /// <summary>The hash of the library, or null while the owner has to set a password.</summary>
    public string? PasswordHash { get; set; }

    /// <summary>Changes with the password and with the second step, and makes a half-finished sign-in worthless.</summary>
    public string SecurityStamp { get; set; } = "";

    /// <summary>
    /// The secret of the second step, encrypted. While <see cref="SecondStepSetAt"/> is null it is only
    /// offered, and its owner has not shown yet that the app works.
    /// </summary>
    public string? AuthenticatorKey { get; set; }

    /// <summary>The recovery codes that are left, encrypted.</summary>
    public string? RecoveryCodes { get; set; }

    public DateTimeOffset? SecondStepSetAt { get; set; }

    /// <summary>The failed attempts since the last complete sign-in or the last lock.</summary>
    public int FailedAttempts { get; private set; }

    public DateTimeOffset? LockedUntil { get; private set; }

    public byte[]? SetupLinkHash { get; private set; }

    public DateTimeOffset? SetupLinkEndsAt { get; private set; }

    public bool IsComplete => PasswordHash is not null && SecondStepSetAt is not null;

    /// <summary>A new random value for <see cref="SecurityStamp"/>.</summary>
    public static string NewStamp() => RandomNumberGenerator.GetHexString(32, lowercase: true);

    /// <summary>Takes the password away. The owner sets a new one through a setup link.</summary>
    public void TakePassword()
    {
        PasswordHash = null;
        SecurityStamp = NewStamp();
    }

    /// <summary>Takes the second step away, with the recovery codes. The owner sets it up again through a setup link.</summary>
    public void TakeSecondStep()
    {
        AuthenticatorKey = null;
        SecondStepSetAt = null;
        RecoveryCodes = null;
        SecurityStamp = NewStamp();
    }

    public bool IsLocked(DateTimeOffset now) => LockedUntil > now;

    /// <summary>Counts a wrong password or a wrong code. The last one that is allowed locks the account.</summary>
    public void CountFailure(int allowed, TimeSpan pause, DateTimeOffset now)
    {
        FailedAttempts++;
        if (FailedAttempts >= allowed)
        {
            FailedAttempts = 0;
            LockedUntil = now + pause;
        }
    }

    /// <summary>A sign-in was complete, so the next failure is the first one again.</summary>
    public void ForgetFailures()
    {
        FailedAttempts = 0;
        LockedUntil = null;
    }

    /// <summary>A new link takes the place of the one before it.</summary>
    public void Offer(byte[] linkHash, DateTimeOffset endsAt) => (SetupLinkHash, SetupLinkEndsAt) = (linkHash, endsAt);

    public void EndSetupLink() => (SetupLinkHash, SetupLinkEndsAt) = (null, null);

    public bool HasOpenSetupLink(DateTimeOffset now) => SetupLinkHash is not null && now < SetupLinkEndsAt;
}
