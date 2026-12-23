using Taxi.Shared.Staff;

namespace Taxi.Shared.Realtime;

/// <summary>Who gets a message: every open connection of one account, or of the staff who hold a permission.</summary>
public sealed record RealtimeReceiver
{
    private RealtimeReceiver(RealtimeHubs hub, string group) => (Hub, Group) = (hub, group);

    /// <summary>The one hub of the receiver.</summary>
    public RealtimeHubs Hub { get; }

    /// <summary>The name that all connections of the receiver share within the hub.</summary>
    public string Group { get; }

    public static RealtimeReceiver Rider(Guid riderId) => new(RealtimeHubs.Rider, riderId.ToString());

    public static RealtimeReceiver Driver(Guid driverId) => new(RealtimeHubs.Driver, driverId.ToString());

    /// <param name="permission">One of <see cref="Permissions"/>.</param>
    public static RealtimeReceiver StaffWith(string permission) => Permissions.All.Contains(permission)
        ? new(RealtimeHubs.Admin, permission)
        : throw new ArgumentException($"'{permission}' is no permission.", nameof(permission));
}
