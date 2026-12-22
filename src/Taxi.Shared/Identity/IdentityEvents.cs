using Taxi.Shared.Events;
using Taxi.Shared.Requests;

namespace Taxi.Shared.Identity;

/// <summary>A rider gave a name, and the account is active. The event does not hold the name.</summary>
public sealed record RiderRegistered(Guid RiderId) : IDomainEvent
{
    public static string EventName => "identity.rider.registered.v1";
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
    /// <summary>The user signed out.</summary>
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
