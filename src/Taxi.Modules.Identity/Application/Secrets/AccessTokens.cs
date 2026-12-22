using System.Text.Json;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Taxi.Modules.Identity.Domain;

namespace Taxi.Modules.Identity.Application.Secrets;

/// <summary>
/// Writes and reads access tokens: a JWT with HMAC-SHA256, because only this server reads it. It names
/// the account, its kind, the session and the device, and nothing of the person.
/// </summary>
internal sealed class AccessTokens(IdentityKeys keys, TimeProvider clock)
{
    private const string SessionClaim = "sid";

    private readonly JsonWebTokenHandler _handler = new();
    private readonly TokenValidationParameters _rules = Rules(keys, clock);

    /// <summary>The access token of the newest tokens of a session. The same tokens give the same text.</summary>
    public string Write(Session session) => _handler.CreateToken(
        JsonSerializer.Serialize(new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["sub"] = session.AccountId,
            ["kind"] = session.AccountKind.ToString(),
            [SessionClaim] = session.Id,
            ["did"] = session.DeviceId,
            ["iat"] = session.TokensIssuedAt.ToUnixTimeSeconds(),
            ["exp"] = session.AccessTokenExpiresAt.ToUnixTimeSeconds(),
        }),
        new SigningCredentials(KeyOf(keys.Current), SecurityAlgorithms.HmacSha256));

    /// <summary>The session of a token, or null when the token is not ours, was changed, or has ended.</summary>
    public async Task<Guid?> ReadAsync(string token)
    {
        var result = await _handler.ValidateTokenAsync(token, _rules);
        return result.IsValid
            && result.Claims.TryGetValue(SessionClaim, out var session)
            && Guid.TryParse(session as string, out var id)
                ? id
                : null;
    }

    private static TokenValidationParameters Rules(IdentityKeys keys, TimeProvider clock) => new()
    {
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        IssuerSigningKeys = [.. keys.Accepted.Select(KeyOf)],
        ValidateIssuerSigningKey = true,
        RequireSignedTokens = true,
        RequireExpirationTime = true,
        // The library would ask the clock of the computer.
        LifetimeValidator = (_, end, _, _) => end is { } last && clock.GetUtcNow().UtcDateTime < last,
        // The key signs nothing but these tokens, so there is no other issuer and no other reader.
        ValidateIssuer = false,
        ValidateAudience = false,
    };

    private static SymmetricSecurityKey KeyOf(KeySet key) => new(key.AccessToken) { KeyId = key.Id };
}
