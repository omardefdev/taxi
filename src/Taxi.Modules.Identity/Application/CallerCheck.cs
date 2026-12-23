using Taxi.Modules.Identity.Application.Secrets;
using Taxi.Shared.Errors;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Application;

/// <summary>
/// Says who sends a request. The token names the session, and the database says whether the session
/// is alive. With one question by its key per request, an ended session is refused at once by every server.
/// </summary>
internal sealed class CallerCheck(AccessTokens tokens, ISessionStore sessions) : ICallerCheck
{
    public async Task<Caller> CheckAsync(string? accessToken, CallerRule rule, CancellationToken cancellationToken)
    {
        var session = accessToken is null ? null : await tokens.ReadAsync(accessToken);
        var live = session is { } id ? await sessions.FindCallerAsync(id, cancellationToken) : null;
        if (live is null)
        {
            // Whoever was blocked learns it here, and not only at the next sign-in (F-16 AC-2).
            throw new AppException(session is { } ended && await sessions.EndedByBlockAsync(ended, cancellationToken)
                ? IdentityErrors.AccountBlocked
                : IdentityErrors.SessionExpired);
        }

        if (rule.Kind is { } kind && kind != live.Caller.Kind)
        {
            // For the other kind of account the path does not exist (RL-6).
            throw new AppException(CommonErrors.NotFound);
        }

        return live.IsRegistering && !rule.OpenWhileRegistering
            ? throw new AppException(IdentityErrors.ConsentRequired)
            : live.Caller;
    }
}
