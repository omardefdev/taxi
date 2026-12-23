using System.Buffers.Text;
using System.Security.Cryptography;

namespace Taxi.Modules.Identity.Application.Secrets;

/// <summary>
/// The last part of a setup link: the account (16 bytes) and a secret (32), as base64url. Only its
/// hash is stored.
/// </summary>
internal sealed class SetupToken
{
    private const int AccountBytes = 16;
    private const int SecretBytes = 32;

    private readonly byte[] _bytes;

    private SetupToken(byte[] bytes)
    {
        _bytes = bytes;
        AccountId = new Guid(bytes.AsSpan(0, AccountBytes), bigEndian: true);
        // The secret has 256 bits, so a plain hash cannot be tried backwards.
        Hash = SHA256.HashData(bytes);
    }

    public Guid AccountId { get; }

    /// <summary>What the database keeps.</summary>
    public byte[] Hash { get; }

    /// <summary>The token itself. It is shown once, and nowhere else.</summary>
    public string Reveal() => Base64Url.EncodeToString(_bytes);

    public static SetupToken New(Guid accountId) =>
        new([.. accountId.ToByteArray(bigEndian: true), .. RandomNumberGenerator.GetBytes(SecretBytes)]);

    public bool Is(byte[]? hash) => hash is not null && CryptographicOperations.FixedTimeEquals(Hash, hash);

    /// <summary>Reads the part of an address. Null when it cannot be a token.</summary>
    public static SetupToken? Read(string? text)
    {
        var bytes = new byte[AccountBytes + SecretBytes];
        return text?.Length == Base64Url.GetEncodedLength(bytes.Length)
            && Base64Url.IsValid(text)
            && Base64Url.TryDecodeFromChars(text, bytes, out var written)
            && written == bytes.Length
                ? new(bytes)
                : null;
    }
}
