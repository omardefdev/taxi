using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Settings;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Identity.Application.Staff;

/// <summary>
/// Decides on every request of the panel whether its session is still open, and what its staff member
/// may do now (PLAN-06 section 3.4). Nothing about it is remembered between two requests.
/// </summary>
internal sealed class StaffSessions(IStaffStore store, ISettings settings, TimeProvider clock) : IStaffSessions
{
    public async Task<StaffCaller?> FindAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        if (await store.TouchSessionAsync(sessionId, await IdleSinceAsync(cancellationToken), cancellationToken) is not { } accountId)
        {
            // For the record. A session that has ended for another reason keeps that one.
            await store.EndSessionAsync(sessionId, StaffSessionEnd.Idle, cancellationToken);
            return null;
        }

        // A reset and a disabled account have ended the session already. This is the second look.
        return await store.FindAsync(accountId, cancellationToken) is { } member && MayWork(member)
            ? Describe(member.Account, sessionId)
            : null;
    }

    public async Task<IReadOnlyList<StaffCaller>> FindOpenAsync(IReadOnlyCollection<Guid> sessionIds, CancellationToken cancellationToken) =>
    [
        .. (await store.FindOpenAsync(sessionIds, await IdleSinceAsync(cancellationToken), cancellationToken))
            .Where(session => MayWork(session.Value))
            .Select(session => Describe(session.Value.Account, session.Key)),
    ];

    /// <summary>A session whose last request came before this moment is over.</summary>
    private async Task<DateTimeOffset> IdleSinceAsync(CancellationToken cancellationToken) =>
        clock.GetUtcNow() - TimeSpan.FromMinutes(await settings.GetAsync(AuthSettings.StaffIdleMinutes, cancellationToken));

    private static bool MayWork(StaffMember member) =>
        member.Account.State == StaffState.Active && member.Credentials.IsComplete;

    private static StaffCaller Describe(StaffAccount account, Guid sessionId) => new()
    {
        AccountId = account.Id,
        SessionId = sessionId,
        UserName = account.UserName,
        Name = account.Name,
        Language = account.Language,
        Roles = [.. account.Roles.OrderBy(role => role.Id).Select(role => role.Name)],
        Permissions = account.Roles.SelectMany(role => role.Permissions).ToHashSet(StringComparer.Ordinal),
    };
}
