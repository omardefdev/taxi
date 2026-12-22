namespace Taxi.Shared;

/// <summary>The nine modules of the server. This is the one source of their names.</summary>
public static class ModuleNames
{
    public const string Identity = "Identity";
    public const string Catalog = "Catalog";
    public const string Trips = "Trips";
    public const string Dispatch = "Dispatch";
    public const string Tracking = "Tracking";
    public const string Payments = "Payments";
    public const string Messaging = "Messaging";
    public const string Support = "Support";
    public const string Admin = "Admin";

    /// <summary>All nine names, in the order of BUILD-PLAN.</summary>
    public static IReadOnlyList<string> All { get; } =
    [
        Identity,
        Catalog,
        Trips,
        Dispatch,
        Tracking,
        Payments,
        Messaging,
        Support,
        Admin,
    ];
}
