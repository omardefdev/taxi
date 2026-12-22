using System.Security.Cryptography;
using System.Text;

namespace Taxi.Modules.Identity.Application.Secrets;

/// <summary>
/// The keys of the server. What it writes is written with the first one. What it reads may come from
/// each of them, so a key can be changed while sessions go on.
/// </summary>
internal sealed class IdentityKeys
{
    public IdentityKeys(IReadOnlyList<KeySet> accepted)
    {
        ArgumentOutOfRangeException.ThrowIfZero(accepted.Count);
        Accepted = accepted;
    }

    public KeySet Current => Accepted[0];

    public IReadOnlyList<KeySet> Accepted { get; }
}

/// <summary>
/// One signing key of the configuration, as a key of its own for each use. A weakness of one use
/// then gives nothing for another.
/// </summary>
internal sealed class KeySet
{
    /// <summary>As long as the hash, so the key is never the weakest part.</summary>
    public const int Bytes = 32;

    public KeySet(byte[] signingKey)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(signingKey.Length, Bytes);
        Id = Convert.ToHexStringLower(For(signingKey, "key id", 8));
        AccessToken = For(signingKey, "access token");
        Code = For(signingKey, "verification code");
        RefreshTokenMark = For(signingKey, "refresh token mark");
        NextRefreshToken = For(signingKey, "next refresh token");
    }

    /// <summary>Names the key in the header of an access token, and does not help to find it.</summary>
    public string Id { get; }

    public byte[] AccessToken { get; }

    public byte[] Code { get; }

    public byte[] RefreshTokenMark { get; }

    public byte[] NextRefreshToken { get; }

    private static byte[] For(byte[] signingKey, string use, int length = Bytes) => HKDF.DeriveKey(
        HashAlgorithmName.SHA256, signingKey, length, salt: null, info: Encoding.ASCII.GetBytes("taxi identity 1: " + use));
}
