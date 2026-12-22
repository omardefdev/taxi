namespace Taxi.Shared.Requests;

/// <summary>
/// Answers who sends a request. The module Identity implements it, and the host asks it before an
/// endpoint runs. An endpoint reads the answer from <see cref="IRequestContext"/>.
/// </summary>
public interface ICallerCheck
{
    /// <summary>
    /// The caller of a token, when the session is alive and the rule lets it pass. Otherwise it fails
    /// with the error that the app receives.
    /// </summary>
    Task<Caller> CheckAsync(string? accessToken, CallerRule rule, CancellationToken cancellationToken);
}

/// <summary>What an endpoint asks of its caller.</summary>
/// <param name="Kind">The kind of account that the endpoint is for, or null when both may call it.</param>
/// <param name="OpenWhileRegistering">Whether a rider who has not finished the registration may call it.</param>
public sealed record CallerRule(AccountKind? Kind, bool OpenWhileRegistering);
