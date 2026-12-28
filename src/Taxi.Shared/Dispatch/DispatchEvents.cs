using Taxi.Shared.Events;

namespace Taxi.Shared.Dispatch;

/// <summary>
/// A driver who is online was present and is silent now. It is published once for each silence. The driver is the
/// ordering key.
/// </summary>
public sealed record DriverPresenceEnded(Guid DriverId) : IDomainEvent
{
    public static string EventName => "dispatch.driver.presence_ended.v1";
}
