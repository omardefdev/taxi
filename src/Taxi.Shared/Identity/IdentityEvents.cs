using Taxi.Shared.Events;
using Taxi.Shared.Requests;

namespace Taxi.Shared.Identity;

/// <summary>A rider gave a name and accepted both documents, and the account is active. The event does not hold the name.</summary>
public sealed record RiderRegistered(Guid RiderId) : IDomainEvent
{
    public static string EventName => "identity.rider.registered.v1";
}

/// <summary>
/// A rider deleted the account, for good. A module that keeps something of a rider outside a trip and a financial record
/// removes it now. The event holds the identifier and nothing else, because the name and the number are gone.
/// </summary>
public sealed record RiderDeleted(Guid RiderId) : IDomainEvent
{
    public static string EventName => "identity.rider.deleted.v1";
}

/// <summary>Somebody signed in with a code.</summary>
public sealed record SessionStarted(Guid SessionId, Guid AccountId, AccountKind AccountKind, Guid DeviceId) : IDomainEvent
{
    public static string EventName => "identity.session.started.v1";
}

/// <summary>A session has ended, and its tokens are refused. What is open for it, such as a connection, has to close.</summary>
public sealed record SessionEnded(
    Guid SessionId, Guid AccountId, AccountKind AccountKind, Guid DeviceId, SessionEndReason Reason) : IDomainEvent
{
    public static string EventName => "identity.session.ended.v1";
}

/// <summary>Why a session ended.</summary>
public enum SessionEndReason
{
    /// <summary>The user signed out, or deleted the account.</summary>
    SignedOut,

    /// <summary>The same account signed in again on the same device.</summary>
    SignedInAgain,

    /// <summary>The driver signed in on another device.</summary>
    AnotherDevice,

    /// <summary>A refresh token was used a second time, so somebody has a copy.</summary>
    TokenReused,

    /// <summary>Staff blocked the rider or suspended the driver.</summary>
    AccountBlocked,
}
