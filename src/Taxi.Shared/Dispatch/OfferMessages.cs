using Taxi.Shared.Realtime;

namespace Taxi.Shared.Dispatch;

/// <summary>What became of an offer. It gets its result once, and only the trip itself may correct it later.</summary>
public enum OfferResult
{
    /// <summary>It waits for its driver.</summary>
    Open,

    /// <summary>Its driver has the trip.</summary>
    Accepted,

    /// <summary>Its driver said no.</summary>
    Rejected,

    /// <summary>Its deadline passed without an answer.</summary>
    Expired,

    /// <summary>The system ended it before its driver answered.</summary>
    Withdrawn,
}

/// <summary>
/// A driver has a new offer. It goes to him alone. It says nothing of the trip: an app reads the card through
/// <c>GET /driver/offers/current</c>.
/// </summary>
/// <param name="OfferId">The offer.</param>
/// <param name="Deadline">From this moment on the server takes no answer.</param>
public sealed record OfferCreated(Guid OfferId, DateTimeOffset Deadline) : IRealtimeEvent
{
    public static RealtimeEventType EventType { get; } = new(ModuleNames.Dispatch, "OfferCreated", Version: 1, RealtimeHubs.Driver);
}

/// <summary>
/// An open offer ended without an answer of its driver. It goes to him alone. It does not come after his own acceptance
/// and rejection.
/// </summary>
/// <param name="OfferId">The offer.</param>
/// <param name="Result"><see cref="OfferResult.Expired"/> or <see cref="OfferResult.Withdrawn"/>.</param>
public sealed record OfferWithdrawn(Guid OfferId, OfferResult Result) : IRealtimeEvent
{
    public static RealtimeEventType EventType { get; } = new(ModuleNames.Dispatch, "OfferWithdrawn", Version: 1, RealtimeHubs.Driver);
}
