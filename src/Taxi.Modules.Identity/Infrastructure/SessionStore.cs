using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Identity.Application;
using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Identity;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Infrastructure;

/// <summary>Keeps the devices and the sessions in <c>identity.devices</c> and <c>identity.sessions</c>.</summary>
internal sealed class SessionStore(IdentityDbContext context) : ISessionStore
{
    public Task<Device?> FindDeviceAsync(
        AccountKind kind, Guid accountId, Guid appDeviceId, CancellationToken cancellationToken) =>
        context.Devices.SingleOrDefaultAsync(
            device => device.AccountKind == kind && device.AccountId == accountId && device.AppDeviceId == appDeviceId,
            cancellationToken);

    public Task<Device> GetDeviceAsync(Guid id, CancellationToken cancellationToken) =>
        context.Devices.SingleAsync(device => device.Id == id, cancellationToken);

    public async Task<Session?> LockAsync(Guid id, CancellationToken cancellationToken) =>
        (await context.Sessions.FromSql($"SELECT * FROM identity.sessions WHERE id = {id} FOR UPDATE")
            .ToListAsync(cancellationToken)).SingleOrDefault();

    public async Task<IReadOnlyList<Session>> LockLiveAsync(
        AccountKind kind, Guid accountId, CancellationToken cancellationToken)
    {
        // Always in the same order, so that two steps never wait for each other.
        var name = kind.ToString();
        return await context.Sessions
            .FromSql($"SELECT * FROM identity.sessions WHERE account_id = {accountId} AND account_kind = {name} AND ended_at IS NULL ORDER BY id FOR UPDATE")
            .ToListAsync(cancellationToken);
    }

    public Task<bool> HasNewerAsync(Session session, CancellationToken cancellationToken) =>
        context.Sessions.AnyAsync(
            other => other.AccountId == session.AccountId
                && other.AccountKind == session.AccountKind
                && other.EndedAt == null
                && other.StartedAt > session.StartedAt,
            cancellationToken);

    public Task<LiveCaller?> FindCallerAsync(Guid sessionId, CancellationToken cancellationToken) =>
        context.Sessions
            .Where(session => session.Id == sessionId && session.EndedAt == null)
            .Select(session => new LiveCaller(
                new Caller(session.AccountId, session.AccountKind, session.Id, session.DeviceId),
                session.AccountKind == AccountKind.Rider
                    && context.Riders.Any(rider => rider.Id == session.AccountId && rider.State == RiderState.Registering)))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<bool> EndedByBlockAsync(Guid sessionId, CancellationToken cancellationToken) =>
        context.Sessions.AnyAsync(
            session => session.Id == sessionId
                && session.EndReason == SessionEndReason.AccountBlocked
                && (session.AccountKind == AccountKind.Rider
                    ? context.Riders.Any(rider => rider.Id == session.AccountId && rider.State == RiderState.Blocked)
                    : context.Drivers.Any(driver => driver.Id == session.AccountId && driver.State == DriverState.Suspended)),
            cancellationToken);

    public async Task<IReadOnlySet<Guid>> FindLiveAsync(
        IReadOnlyCollection<Guid> sessionIds, DateTimeOffset moment, CancellationToken cancellationToken) =>
        await context.Sessions
            .Where(session => sessionIds.Contains(session.Id) && session.EndedAt == null && session.RefreshTokenExpiresAt > moment)
            .Select(session => session.Id)
            .ToHashSetAsync(cancellationToken);

    public async Task RemoveAllAsync(AccountKind kind, Guid accountId, CancellationToken cancellationToken)
    {
        var devices = context.Devices.Where(device => device.AccountId == accountId && device.AccountKind == kind);
        await context.PushTokens.Where(token => devices.Any(device => device.Id == token.DeviceId)).ExecuteDeleteAsync(cancellationToken);
        await context.Sessions.Where(session => session.AccountId == accountId && session.AccountKind == kind).ExecuteDeleteAsync(cancellationToken);
        await devices.ExecuteDeleteAsync(cancellationToken);
        // The ends that this step wrote are gone with their rows. Only their events are saved.
        foreach (var gone in context.ChangeTracker.Entries().Where(entry => entry.Entity is Session or Device or PushToken).ToList())
        {
            gone.State = EntityState.Detached;
        }
    }

    public void Add(Device device) => context.Devices.Add(device);

    public void Add(Session session) => context.Sessions.Add(session);
}
