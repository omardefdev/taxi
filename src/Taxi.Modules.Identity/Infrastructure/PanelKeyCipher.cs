using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.XmlEncryption;
using Microsoft.Extensions.DependencyInjection;

namespace Taxi.Modules.Identity.Infrastructure;

/// <summary>
/// Encrypts the secret part of an entry of the key ring with the key of the configuration: AES-256-GCM
/// of the platform, with a random nonce for each entry. What it reads may come from the key before.
/// </summary>
internal sealed class PanelKeyCipher
{
    /// <summary>The element that takes the place of the secret part.</summary>
    public const string Element = "taxiPanelKey";

    private const int NonceBytes = 12;
    private const int TagBytes = 16;

    private readonly IReadOnlyList<byte[]> _keys;

    /// <param name="configured">The key in force, and after it the one before, when there is one.</param>
    public PanelKeyCipher(IReadOnlyList<byte[]> configured)
    {
        ArgumentOutOfRangeException.ThrowIfZero(configured.Count);
        _keys = [.. configured.Select(key => HKDF.DeriveKey(
            HashAlgorithmName.SHA256, key, ConfiguredKeys.Bytes, salt: null, info: "taxi panel 1: key ring"u8.ToArray()))];
    }

    public XElement Seal(XElement secret)
    {
        var plain = Encoding.UTF8.GetBytes(secret.ToString(SaveOptions.DisableFormatting));
        var whole = new byte[NonceBytes + plain.Length + TagBytes];
        var nonce = whole.AsSpan(0, NonceBytes);
        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(_keys[0], TagBytes);
        aes.Encrypt(nonce, plain, whole.AsSpan(NonceBytes, plain.Length), whole.AsSpan(NonceBytes + plain.Length));
        return new(Element, Convert.ToBase64String(whole));
    }

    public XElement Open(XElement sealedSecret) => Open(sealedSecret, out _);

    /// <param name="sealedSecret">What <see cref="Seal"/> gave.</param>
    /// <param name="isCurrent">Whether it was the key in force.</param>
    public XElement Open(XElement sealedSecret, out bool isCurrent)
    {
        var whole = Convert.FromBase64String(sealedSecret.Value).AsSpan();
        var plain = new byte[whole.Length - NonceBytes - TagBytes];
        isCurrent = true;
        foreach (var key in _keys)
        {
            using var aes = new AesGcm(key, TagBytes);
            try
            {
                aes.Decrypt(whole[..NonceBytes], whole[NonceBytes..^TagBytes], whole[^TagBytes..], plain);
                return XElement.Parse(Encoding.UTF8.GetString(plain));
            }
            catch (AuthenticationTagMismatchException)
            {
                isCurrent = false;
            }
        }

        // The framework would make a new key ring in silence, and every second step of staff would be lost.
        throw new InvalidOperationException(
            $"{ConfiguredKeys.Panel} has no key that opens the entries of identity.panel_keys. See docs/dev/README.md.");
    }
}

/// <summary>How the framework calls the cipher when it writes an entry.</summary>
internal sealed class PanelKeyEncryptor(PanelKeyCipher cipher) : IXmlEncryptor
{
    public EncryptedXmlInfo Encrypt(XElement plaintextElement) => new(cipher.Seal(plaintextElement), typeof(PanelKeyDecryptor));
}

/// <summary>
/// How the framework calls the cipher when it reads an entry. The name of this class is in every row
/// of <c>identity.panel_keys</c>, so it stays as it is.
/// </summary>
internal sealed class PanelKeyDecryptor : IXmlDecryptor
{
    private readonly PanelKeyCipher _cipher;

    // The framework looks for exactly this constructor.
    public PanelKeyDecryptor(IServiceProvider services) => _cipher = services.GetRequiredService<PanelKeyCipher>();

    public XElement Decrypt(XElement encryptedElement) => _cipher.Open(encryptedElement);
}
