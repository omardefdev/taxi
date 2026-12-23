using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Identity.Application.Staff;
using Taxi.Modules.Identity.Domain;

namespace Taxi.Modules.Identity.Infrastructure;

/// <summary>Keeps the accounts and the roles of staff in the tables <c>identity.staff_</c>.</summary>
internal sealed class StaffStore(IdentityDbContext context, TimeProvider clock) : IStaffStore
{
    public async Task<IReadOnlyList<StaffMember>> ListAsync(CancellationToken cancellationToken)
    {
        var accounts = await context.StaffAccounts.AsNoTracking()
            .Include(account => account.Roles).OrderBy(account => account.UserNameKey).ToListAsync(cancellationToken);
        var credentials = await context.StaffCredentials.AsNoTracking().ToDictionaryAsync(row => row.AccountId, cancellationToken);
        return [.. accounts.Where(account => credentials.ContainsKey(account.Id)).Select(account => new StaffMember(account, credentials[account.Id]))];
    }

    public async Task<StaffMember?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await context.StaffAccounts.AsNoTracking()
            .Include(account => account.Roles).SingleOrDefaultAsync(account => account.Id == id, cancellationToken) is { } account
            ? new(account, await context.StaffCredentials.AsNoTracking().SingleAsync(row => row.AccountId == id, cancellationToken))
            : null;

    public async Task<StaffAccount?> LockAsync(Guid id, CancellationToken cancellationToken)
    {
        var account = (await context.StaffAccounts.FromSql($"SELECT * FROM identity.staff_accounts WHERE id = {id} FOR UPDATE")
            .ToListAsync(cancellationToken)).SingleOrDefault();
        if (account is not null)
        {
            await context.Entry(account).Collection(row => row.Roles).LoadAsync(cancellationToken);
        }

        return account;
    }

    public async Task<StaffCredentials> LockCredentialsAsync(Guid accountId, CancellationToken cancellationToken) =>
        (await context.StaffCredentials.FromSql($"SELECT * FROM identity.staff_credentials WHERE account_id = {accountId} FOR UPDATE")
            .ToListAsync(cancellationToken)).Single();

    public async Task<Guid?> FindIdAsync(string userNameKey, CancellationToken cancellationToken) =>
        await context.StaffAccounts.Where(account => account.UserNameKey == userNameKey)
            .Select(account => (Guid?)account.Id).SingleOrDefaultAsync(cancellationToken);

    public Task<bool> HasAnotherAdministratorAsync(Guid accountId, CancellationToken cancellationToken) =>
        context.StaffAccounts.AnyAsync(
            account => account.Id != accountId
                && account.State == StaffState.Active
                && account.Roles.Any(role => role.Initial == InitialRole.SystemAdmin)
                && context.StaffCredentials.Any(credentials =>
                    credentials.AccountId == account.Id && credentials.PasswordHash != null && credentials.SecondStepSetAt != null),
            cancellationToken);

    public async Task<IReadOnlyList<StaffRole>> RolesAsync(CancellationToken cancellationToken) =>
        await context.StaffRoles.ToListAsync(cancellationToken);

    public Task<bool> IsHeldAsync(Guid roleId, CancellationToken cancellationToken) =>
        context.StaffAccounts.AnyAsync(account => account.Roles.Any(role => role.Id == roleId), cancellationToken);

    public Task EndSessionsAsync(Guid accountId, StaffSessionEnd reason, CancellationToken cancellationToken) =>
        EndAsync(context.StaffSessions.Where(session => session.AccountId == accountId), reason, cancellationToken);

    public async Task<Guid?> TouchSessionAsync(Guid sessionId, DateTimeOffset after, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        // One statement, so that a sign-out at the same moment is not lost.
        return (await context.Database.SqlQuery<Guid?>(
            $"""
            UPDATE identity.staff_sessions SET last_request_at = greatest(last_request_at, {now})
            WHERE id = {sessionId} AND ended_at IS NULL AND last_request_at > {after}
            RETURNING account_id AS "Value"
            """).ToListAsync(cancellationToken)).SingleOrDefault();
    }

    public async Task<IReadOnlyDictionary<Guid, StaffMember>> FindOpenAsync(
        IReadOnlyCollection<Guid> sessionIds, DateTimeOffset after, CancellationToken cancellationToken)
    {
        var open = await context.StaffSessions
            .Where(session => sessionIds.Contains(session.Id) && session.EndedAt == null && session.LastRequestAt > after)
            .ToDictionaryAsync(session => session.Id, session => session.AccountId, cancellationToken);
        var ids = open.Values.Distinct().ToList();
        var accounts = await context.StaffAccounts.AsNoTracking()
            .Include(account => account.Roles).Where(account => ids.Contains(account.Id)).ToListAsync(cancellationToken);
        var credentials = await context.StaffCredentials.AsNoTracking()
            .Where(row => ids.Contains(row.AccountId)).ToDictionaryAsync(row => row.AccountId, cancellationToken);
        var members = accounts.ToDictionary(account => account.Id, account => new StaffMember(account, credentials[account.Id]));
        return open.ToDictionary(session => session.Key, session => members[session.Value]);
    }

    public async Task<bool> EndSessionAsync(Guid sessionId, StaffSessionEnd reason, CancellationToken cancellationToken) =>
        await EndAsync(context.StaffSessions.Where(session => session.Id == sessionId), reason, cancellationToken) == 1;

    public void Add(StaffSession session) => context.StaffSessions.Add(session);

    public void Add(StaffAccount account, StaffCredentials credentials)
    {
        context.StaffAccounts.Add(account);
        context.StaffCredentials.Add(credentials);
    }

    public void MarkChanged(StaffAccount account) => context.Entry(account).State = EntityState.Modified;

    public void Add(StaffRole role) => context.StaffRoles.Add(role);

    public void Remove(StaffRole role) => context.StaffRoles.Remove(role);

    /// <summary>Ends those that are alive. A session ends once, and the first reason stays.</summary>
    private Task<int> EndAsync(IQueryable<StaffSession> sessions, StaffSessionEnd reason, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        return sessions.Where(session => session.EndedAt == null).ExecuteUpdateAsync(
            set => set.SetProperty(session => session.EndedAt, now).SetProperty(session => session.EndReason, reason),
            cancellationToken);
    }
}
