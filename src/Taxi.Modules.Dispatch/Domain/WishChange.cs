using Taxi.Shared.Dispatch;

namespace Taxi.Modules.Dispatch.Domain;

/// <summary>Why the wish of a driver changed.</summary>
internal enum WishReason
{
    /// <summary>The driver chose it in the app.</summary>
    DriverAsked,

    /// <summary>The driver signed out.</summary>
    SignedOut,

    /// <summary>The driver signed in again on the same device.</summary>
    SignedInAgain,

    /// <summary>The driver signed in on another device.</summary>
    AnotherDevice,

    /// <summary>Somebody had a copy of a token, so the session ended.</summary>
    TokenReused,

    /// <summary>Staff suspended the driver.</summary>
    AccountBlocked,
}

/// <summary>One change of the wish of a driver. The row stays as it is.</summary>
internal sealed record WishChange
{
    public required Guid Id { get; init; }

    public required Guid DriverId { get; init; }

    public required DateTimeOffset At { get; init; }

    /// <summary>The new wish.</summary>
    public required DriverWish Wish { get; init; }

    public required WishReason Reason { get; init; }

    /// <summary>Whether the change waited for the end of a trip.</summary>
    public required bool AfterTrip { get; init; }
}
