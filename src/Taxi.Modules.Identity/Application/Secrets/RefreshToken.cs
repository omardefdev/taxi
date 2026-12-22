using System.Buffers.Text;
using System.Security.Cryptography;

namespace Taxi.Modules.Identity.Application.Secrets;

/// <summary>
/// A refresh token: the session (16 bytes), a secret (32) and a mark of the server (16), as base64url.
/// Only its hash is stored. The mark tells a token that this server once gave from an invented one,
/// so nobody can end the session of somebody else by guessing.
/// </summary>
internal sealed class RefreshToken
{
    private const int SessionBytes = 16;
    private const int SecretBytes = 32;
    private const int MarkBytes = 16;

    private readonly byte[] _bytes;

    private RefreshToken(byte[] bytes)
    {
        _bytes = bytes;
        SessionId = new Guid(bytes.AsSpan(0, SessionBytes), bigEndian: true);
        // The secret has 256 bits, so a plain hash cannot be tried backwards.
        Hash = SHA256.HashData(bytes);
    }

    public Guid SessionId { get; }

    /// <summary>What the database keeps.</summary>
    public byte[] Hash { get; }

    /// <summary>The token itself. It goes into the answer that issues it, and nowhere else.</summary>
    public string Reveal() => Base64Url.EncodeToString(_bytes);

    /// <summary>The first token of a session.</summary>
    public static RefreshToken First(IdentityKeys keys, Guid sessionId) =>
        Build(keys.Current, sessionId, RandomNumberGenerator.GetBytes(SecretBytes));

    /// <summary>
    /// The token that takes the place of this one. It is made of this token, of a random salt and of a
    /// key, so the same answer can be given again without a token in the database.
    /// </summary>
    public RefreshToken Next(IdentityKeys keys, out byte[] salt)
    {
        salt = RandomNumberGenerator.GetBytes(SecretBytes);
        return Next(keys.Current, salt);
    }

    /// <summary>The token that took the place of this one, or null when no accepted key gives it.</summary>
    public RefreshToken? NextAgain(IdentityKeys keys, byte[] salt, byte[] hash) =>
        keys.Accepted.Select(key => Next(key, salt)).FirstOrDefault(next => next.Is(hash));

    /// <summary>Whether the stored hash is the one of this token.</summary>
    public bool Is(byte[]? hash) => hash is not null && CryptographicOperations.FixedTimeEquals(Hash, hash);

    /// <summary>Whether this server gave the token at some time.</summary>
    public bool IsGenuine(IdentityKeys keys)
    {
        var genuine = false;
        foreach (var key in keys.Accepted)
        {
            genuine |= CryptographicOperations.FixedTimeEquals(
                Mark(key, _bytes.AsSpan(0, SessionBytes + SecretBytes)), _bytes.AsSpan(SessionBytes + SecretBytes));
        }

        return genuine;
    }

    /// <summary>Reads what an app sent. Null when it cannot be a token.</summary>
    public static RefreshToken? Read(string text)
    {
        var bytes = new byte[SessionBytes + SecretBytes + MarkBytes];
        return text.Length == Base64Url.GetEncodedLength(bytes.Length)
            && Base64Url.IsValid(text)
            && Base64Url.TryDecodeFromChars(text, bytes, out var written)
            && written == bytes.Length
                ? new(bytes)
                : null;
    }

    private RefreshToken Next(KeySet key, byte[] salt)
    {
        byte[] content = [.. _bytes, .. salt];
        return Build(key, SessionId, HMACSHA256.HashData(key.NextRefreshToken, content));
    }

    private static RefreshToken Build(KeySet key, Guid sessionId, byte[] secret)
    {
        byte[] content = [.. sessionId.ToByteArray(bigEndian: true), .. secret];
        return new([.. content, .. Mark(key, content)]);
    }

    private static byte[] Mark(KeySet key, ReadOnlySpan<byte> content) =>
        HMACSHA256.HashData(key.RefreshTokenMark, content)[..MarkBytes];
}
