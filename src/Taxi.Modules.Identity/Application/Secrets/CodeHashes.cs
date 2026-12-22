using System.Security.Cryptography;
using System.Text;

namespace Taxi.Modules.Identity.Application.Secrets;

/// <summary>
/// Makes verification codes and the hashes that are stored for them. Whoever has the table but not
/// the key cannot try the million codes, because the hash needs the key.
/// </summary>
internal sealed class CodeHashes(IdentityKeys keys)
{
    private const string AllDigits = "0123456789";

    public static string NewCode(int length) => RandomNumberGenerator.GetString(AllDigits, length);

    /// <summary>The hash of a code. The identifier of its row is part of it, so equal codes have different hashes.</summary>
    public byte[] Of(Guid id, string code) => Hash(keys.Current, id, code);

    public bool Matches(Guid id, string code, byte[] hash)
    {
        var matches = false;
        foreach (var key in keys.Accepted)
        {
            matches |= CryptographicOperations.FixedTimeEquals(Hash(key, id, code), hash);
        }

        return matches;
    }

    private static byte[] Hash(KeySet key, Guid id, string code)
    {
        byte[] content = [.. id.ToByteArray(bigEndian: true), .. Encoding.ASCII.GetBytes(code)];
        return HMACSHA256.HashData(key.Code, content);
    }
}
