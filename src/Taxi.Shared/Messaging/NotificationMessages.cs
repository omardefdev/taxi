using Taxi.Shared.Errors;
using Taxi.Shared.Realtime;

namespace Taxi.Shared.Messaging;

/// <summary>
/// A person has a new notification in his list. It goes to his open apps, and holds no text: an app reads the list
/// when it hears this, and by that the server knows that the notification arrived (PLAN-19 section 3.5).
/// </summary>
/// <param name="NotificationId">The notification.</param>
/// <param name="Kind">The key of its row in docs/spec/07-notifications.md, for example <c>ntf.driver_arrived_rider</c>.</param>
/// <param name="TripId">Its trip, or null when it is about none.</param>
public sealed record NotificationCreated(Guid NotificationId, string Kind, Guid? TripId) : IRealtimeEvent
{
    public static RealtimeEventType EventType { get; } =
        new(ModuleNames.Messaging, "NotificationCreated", Version: 1, RealtimeHubs.BothApps);
}

/// <summary>Why a trip needs a person of the administration.</summary>
public enum TripAlertReason
{
    /// <summary>It waits for a staff member who chooses its driver.</summary>
    AssignmentNeeded,

    /// <summary>Its driver reported that the rider did not come.</summary>
    RiderNoShow,

    /// <summary>Nobody confirmed the cash in time.</summary>
    PaymentNotConfirmed,

    /// <summary>Its driver is silent.</summary>
    SignalLost,

    /// <summary>Its trip code opens nothing any more, and a staff member issues a new one.</summary>
    CodeLocked,

    /// <summary>Its final fare is far from the estimated one.</summary>
    FareDifference,

    /// <summary>Its ride had no point that counts, so the planned metres did.</summary>
    NoUsablePoints,
}

/// <summary>
/// A trip needs somebody of the administration. It goes to everybody who holds <c>perm.dispatch.trip.assign</c> and has
/// the channel of the panel open, and it is kept nowhere. Its text names no person, so it travels with the message.
/// </summary>
/// <param name="TripId">The trip.</param>
/// <param name="TripNumber">The number that people say to each other, or null when it is not known.</param>
/// <param name="Reason">Why.</param>
/// <param name="Text">The sentence for the page, in both languages.</param>
public sealed record TripNeedsAttention(Guid TripId, long? TripNumber, TripAlertReason Reason, LocalizedText Text) : IRealtimeEvent
{
    public static RealtimeEventType EventType { get; } =
        new(ModuleNames.Messaging, "TripNeedsAttention", Version: 1, RealtimeHubs.Admin);
}
