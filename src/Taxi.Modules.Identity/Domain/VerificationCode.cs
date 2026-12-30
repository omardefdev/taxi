using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Domain;

/// <summary>What a code was sent for. It serves nothing else.</summary>
internal enum CodePurpose
{
    SignIn,

    AccountDeletion,
}

/// <summary>
/// A code that was sent to a phone number. The rows of a number are also the count of its messages.
/// The code itself is nowhere: the row has only a keyed hash of it.
/// </summary>
internal sealed class VerificationCode
{
    public Guid Id { get; init; }

    /// <summary>The kind of account that the code opens. A code of the rider app opens no driver account.</summary>
    public AccountKind AccountKind { get; init; }

    public CodePurpose Purpose { get; init; }

    public required PhoneNumber Phone { get; init; }

    public required byte[] CodeHash { get; init; }

    public DateTimeOffset SentAt { get; init; }

    /// <summary>The last moment at which the code is right.</summary>
    public DateTimeOffset ExpiresAt { get; init; }

    public int AttemptsLeft { get; private set; }

    /// <summary>When the code was used, or when a newer one took its place.</summary>
    public DateTimeOffset? EndedAt { get; private set; }

    public static VerificationCode Create(
        Guid id,
        AccountKind kind,
        CodePurpose purpose,
        PhoneNumber phone,
        byte[] codeHash,
        int attempts,
        TimeSpan lifetime,
        DateTimeOffset now) => new()
        {
            Id = id,
            AccountKind = kind,
            Purpose = purpose,
            Phone = phone,
            CodeHash = codeHash,
            AttemptsLeft = attempts,
            SentAt = now,
            ExpiresAt = now + lifetime,
        };

    /// <summary>Whether somebody may still try it. The answer does not say why not.</summary>
    public bool CanBeTried(DateTimeOffset now) => EndedAt is null && AttemptsLeft > 0 && now <= ExpiresAt;

    /// <summary>Counts a wrong attempt. Returns how many are left.</summary>
    public int CountWrongAttempt() => --AttemptsLeft;

    /// <summary>The code was used, or a newer one was sent.</summary>
    public void End(DateTimeOffset now) => EndedAt ??= now;
}
