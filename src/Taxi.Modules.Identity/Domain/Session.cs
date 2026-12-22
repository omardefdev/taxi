using Taxi.Shared.Identity;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Domain;

/// <summary>
/// One account on one device, from the sign-in to its end. The row has the hashes of the newest
/// refresh token and of the one before it, and no token.
/// </summary>
internal sealed class Session : IRowVersioned
{
    public Guid Id { get; init; }

    public AccountKind AccountKind { get; init; }

    public Guid AccountId { get; init; }

    public Guid DeviceId { get; init; }

    public DateTimeOffset StartedAt { get; init; }

    public byte[] RefreshTokenHash { get; private set; } = [];

    /// <summary>The token that the newest one replaced. Null until the first refresh.</summary>
    public byte[]? PreviousTokenHash { get; private set; }

    /// <summary>
    /// The random part of the last replacement. Together with the token that was replaced, and with a
    /// key that is not in the database, it gives the newest token again. Alone it gives nothing.
    /// </summary>
    public byte[]? RotationSalt { get; private set; }

    /// <summary>When the newest tokens were made.</summary>
    public DateTimeOffset TokensIssuedAt { get; private set; }

    public DateTimeOffset AccessTokenExpiresAt { get; private set; }

    public DateTimeOffset RefreshTokenExpiresAt { get; private set; }

    public DateTimeOffset? EndedAt { get; private set; }

    public SessionEndReason? EndReason { get; private set; }

    public long RowVersion { get; private set; }

    public Caller Caller => new(AccountId, AccountKind, Id, DeviceId);

    public static Session Start(Guid id, Device device, byte[] refreshTokenHash, DateTimeOffset now, TokenTimes times)
    {
        var session = new Session
        {
            Id = id,
            AccountKind = device.AccountKind,
            AccountId = device.AccountId,
            DeviceId = device.Id,
            StartedAt = now,
        };
        session.Take(refreshTokenHash, times);
        return session;
    }

    /// <summary>Replaces the refresh token. The old one can only be repeated from now on.</summary>
    public void Rotate(byte[] refreshTokenHash, byte[] salt, TokenTimes times)
    {
        PreviousTokenHash = RefreshTokenHash;
        RotationSalt = salt;
        Take(refreshTokenHash, times);
    }

    /// <summary>Ends the session. A session ends once, and the first reason stays.</summary>
    public void End(SessionEndReason reason, DateTimeOffset now)
    {
        if (EndedAt is null)
        {
            EndedAt = now;
            EndReason = reason;
        }
    }

    private void Take(byte[] refreshTokenHash, TokenTimes times)
    {
        RefreshTokenHash = refreshTokenHash;
        TokensIssuedAt = times.IssuedAt;
        AccessTokenExpiresAt = times.AccessTokenExpiresAt;
        RefreshTokenExpiresAt = times.RefreshTokenExpiresAt;
    }
}

/// <summary>When a pair of tokens was made, and until when each one works.</summary>
internal sealed record TokenTimes(
    DateTimeOffset IssuedAt, DateTimeOffset AccessTokenExpiresAt, DateTimeOffset RefreshTokenExpiresAt);
