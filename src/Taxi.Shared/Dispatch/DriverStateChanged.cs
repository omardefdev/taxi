using Taxi.Shared.Realtime;

namespace Taxi.Shared.Dispatch;

/// <summary>
/// The wish of a driver or his presence changed. It goes to that driver alone, and it holds what
/// <c>GET /driver/state</c> holds.
/// </summary>
/// <param name="Wish">Whether the driver wants offers.</param>
/// <param name="OfflineAfterTrip">Whether the driver goes offline when the trip leaves him.</param>
/// <param name="IsPresent">Whether the server got a place of the driver a moment ago.</param>
/// <param name="HoldsTrip">Whether the driver holds a trip.</param>
public sealed record DriverStateChanged(DriverWish Wish, bool OfflineAfterTrip, bool IsPresent, bool HoldsTrip) : IRealtimeEvent
{
    public static RealtimeEventType EventType { get; } =
        new(ModuleNames.Dispatch, "DriverStateChanged", Version: 1, RealtimeHubs.Driver);
}
