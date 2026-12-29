using System.Buffers.Text;
using System.Text.Json;

namespace Taxi.Modules.Messaging.Infrastructure.Fcm;

/// <summary>
/// The access token of the server at Google. It is asked for with a signed request (RFC 7523) and kept in memory until
/// shortly before its end. Several pushes at one moment ask for one token together.
/// </summary>
internal sealed class FcmAccess(ServiceAccount account, FcmCalls calls, TimeProvider clock) : IDisposable
{
    /// <summary>The name of the one who gets the signed request. It stays the same when a proxy brings the request there.</summary>
    private const string Audience = "https://oauth2.googleapis.com/token";

    private const string Scope = "https://www.googleapis.com/auth/firebase.messaging";

    /// <summary>The longest life that Google takes for a signed request.</summary>
    private static readonly TimeSpan RequestLife = TimeSpan.FromHours(1);

    /// <summary>So long before its end a token is not used any more.</summary>
    public static readonly TimeSpan Before = TimeSpan.FromMinutes(5);

    private readonly SemaphoreSlim _turn = new(1);
    private (string Value, DateTimeOffset UsableUntil)? _token;

    /// <param name="refused">The token that the service has just refused, or null.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    public async Task<FcmAnswer<string>> GetAsync(string? refused, CancellationToken cancellationToken)
    {
        await _turn.WaitAsync(cancellationToken);
        try
        {
            if (_token is { } kept && kept.Value != refused && clock.GetUtcNow() < kept.UsableUntil)
            {
                return new(200, kept.Value);
            }

            _token = null;
            var asked = clock.GetUtcNow();
            var answer = await calls.AskForTokenAsync(Write(asked), cancellationToken);
            if (answer.Body is not { } body)
            {
                return new(answer.Status, null, answer.Pause);
            }

            _token = (body.AccessToken, asked.AddSeconds(body.ExpiresIn) - Before);
            return new(answer.Status, body.AccessToken);
        }
        finally
        {
            _turn.Release();
        }
    }

    public void Dispose() => _turn.Dispose();

    /// <summary>The signed request: a JSON Web Token in the compact form.</summary>
    private string Write(DateTimeOffset now)
    {
        var head = JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, string>
        {
            ["alg"] = "RS256",
            ["typ"] = "JWT",
            ["kid"] = account.KeyId,
        });
        var claims = JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, object>
        {
            ["iss"] = account.Email,
            ["scope"] = Scope,
            ["aud"] = Audience,
            ["iat"] = now.ToUnixTimeSeconds(),
            ["exp"] = (now + RequestLife).ToUnixTimeSeconds(),
        });
        var signed = $"{Base64Url.EncodeToString(head)}.{Base64Url.EncodeToString(claims)}";
        return $"{signed}.{Base64Url.EncodeToString(account.Sign(System.Text.Encoding.ASCII.GetBytes(signed)))}";
    }
}
