namespace Taxi.Modules.Identity.Domain;

internal enum StaffSessionEnd
{
    SignedOut,

    /// <summary>No request came for the idle time.</summary>
    Idle,

    PasswordChanged,

    SecondStepChanged,

    AccountDisabled,
}

/// <summary>
/// A session of the panel, from the sign-in to its end. The cookie names the row, and the row decides
/// whether the cookie still opens a page.
/// </summary>
internal sealed class StaffSession
{
    public Guid Id { get; init; }

    public Guid AccountId { get; init; }

    public DateTimeOffset StartedAt { get; init; }

    public DateTimeOffset LastRequestAt { get; init; }

    public DateTimeOffset? EndedAt { get; init; }

    public StaffSessionEnd? EndReason { get; init; }
}
