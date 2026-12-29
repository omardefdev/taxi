using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Taxi.Modules.Messaging.Infrastructure.Fcm;

/// <summary>
/// The key with which this server speaks for the project at Google. It comes from <c>Push:ServiceAccount</c>, as the text
/// of the file that Google gives. Nothing of it stands in a log, also not the name of the project.
/// </summary>
internal sealed partial class ServiceAccount : IDisposable
{
    /// <summary>The name of the setting.</summary>
    public const string Setting = "Push:ServiceAccount";

    /// <summary>A shorter key is none that Google gives.</summary>
    public const int FewestBits = 2048;

    private readonly RSA _key;

    private ServiceAccount(string project, string keyId, string email, RSA key) =>
        (Project, KeyId, Email, _key) = (project, keyId, email, key);

    public string Project { get; }

    public string KeyId { get; }

    public string Email { get; }

    /// <summary>Null when the text is no such key.</summary>
    public static ServiceAccount? Read(string text)
    {
        RSA? key = null;
        try
        {
            using var file = JsonDocument.Parse(text);
            if (TextOf(file, "type") != "service_account"
                || TextOf(file, "project_id") is not { } project || !ProjectName().IsMatch(project)
                || TextOf(file, "private_key_id") is not { } keyId
                || TextOf(file, "client_email") is not { } email
                || TextOf(file, "private_key") is not { } pem)
            {
                return null;
            }

            key = RSA.Create();
            key.ImportFromPem(pem);
            if (key.KeySize < FewestBits)
            {
                key.Dispose();
                return null;
            }

            // The public half alone can sign nothing, and it is better to learn that now.
            key.SignData([], HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            return new(project, keyId, email, key);
        }
        catch (Exception failure) when (failure is JsonException or ArgumentException or CryptographicException)
        {
            // The failure can repeat a part of the text, so nobody gets it.
            key?.Dispose();
            return null;
        }
    }

    /// <summary>Signs with RS256.</summary>
    public byte[] Sign(byte[] data) => _key.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);

    public void Dispose() => _key.Dispose();

    private static string? TextOf(JsonDocument file, string name) =>
        file.RootElement.ValueKind == JsonValueKind.Object
        && file.RootElement.TryGetProperty(name, out var value)
        && value.ValueKind == JsonValueKind.String
        && value.GetString() is { Length: > 0 } text
            ? text
            : null;

    /// <summary>It stands in the address of a question, and the proxy lets no other sign through.</summary>
    [GeneratedRegex(@"\A[a-z0-9-]{1,100}\z")]
    private static partial Regex ProjectName();
}
