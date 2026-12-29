using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Identity.Application;
using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Identity;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Infrastructure;

/// <summary>Keeps the push tokens in <c>identity.push_tokens</c>.</summary>
internal sealed class PushTokenStore(IdentityDbContext context) : IPushTokenStore
{
    public async Task<IReadOnlyList<PushToken>> LockAsync(
        Guid deviceId, PushServiceName service, string value, CancellationToken cancellationToken)
    {
        var name = service.ToString();
        return await context.PushTokens
            .FromSql(
                $"""
                SELECT * FROM identity.push_tokens WHERE device_id = {deviceId} OR (service = {name} AND value = {value})
                ORDER BY device_id FOR UPDATE
                """)
            .ToListAsync(cancellationToken);
    }

    public void Add(PushToken token) => context.PushTokens.Add(token);

    public Task RemoveOfAsync(Guid deviceId, CancellationToken cancellationToken) =>
        context.PushTokens.Where(token => token.DeviceId == deviceId).ExecuteDeleteAsync(cancellationToken);

    public Task ForgetAsync(PushAddress address, CancellationToken cancellationToken) =>
        context.PushTokens
            .Where(token => token.DeviceId == address.DeviceId && token.Service == address.Service && token.Value == address.Token)
            .ExecuteDeleteAsync(cancellationToken);

    public async Task<IReadOnlyList<PushAddress>> ListLiveAsync(
        AccountKind kind, Guid accountId, DateTimeOffset moment, CancellationToken cancellationToken) =>
        await context.PushTokens
            .Where(token => context.Sessions.Any(
                session => session.DeviceId == token.DeviceId
                    && session.AccountId == accountId
                    && session.AccountKind == kind
                    && session.EndedAt == null
                    && session.RefreshTokenExpiresAt > moment))
            .OrderBy(token => token.DeviceId)
            .Select(token => new PushAddress { DeviceId = token.DeviceId, Service = token.Service, Token = token.Value })
            .ToListAsync(cancellationToken);
}
