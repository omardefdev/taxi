namespace Taxi.Shared.Realtime;

/// <summary>
/// What a message of the realtime channel says: the <c>data</c> of the envelope. The module that sends
/// it registers it with <c>AddRealtimeEvent</c>, so that <c>api/realtime.v1.json</c> and the apps know
/// it. A change that is not a new optional property is a new version.
/// </summary>
public interface IRealtimeEvent
{
    static abstract RealtimeEventType EventType { get; }
}

/// <summary>The name of an event and where it may go.</summary>
/// <param name="Module">The one module that sends it, one of <see cref="ModuleNames"/>.</param>
/// <param name="Name">A past tense or a state in <c>PascalCase</c>, for example <c>TripStatusChanged</c>.</param>
/// <param name="Version">The version of the data, from 1.</param>
/// <param name="Hubs">The hubs whose clients know it.</param>
/// <param name="HoldsSecret">Whether the data has a secret, such as a trip code. Such a message is never stored.</param>
public sealed record RealtimeEventType(string Module, string Name, int Version, RealtimeHubs Hubs, bool HoldsSecret = false);

/// <summary>The hubs, docs/spec/02-conventions.md section 2.</summary>
[Flags]
public enum RealtimeHubs
{
    None = 0,
    Rider = 1,
    Driver = 2,
    Admin = 4,
    BothApps = Rider | Driver,
    All = BothApps | Admin,
}
