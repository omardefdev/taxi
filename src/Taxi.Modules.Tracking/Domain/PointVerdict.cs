namespace Taxi.Modules.Tracking.Domain;

/// <summary>
/// What the server says of a point (F-07 BR-2). The table has the name. A point that is not accepted stays in the
/// table, and moves no place, keeps no presence, reaches no rider and is no part of a distance.
/// </summary>
internal enum PointVerdict
{
    /// <summary>It passed every check.</summary>
    Accepted,

    /// <summary>Its time is later than its sending and its arrival.</summary>
    Clock,

    /// <summary>The phone calls it a mock location, while the switch is on.</summary>
    Mock,

    /// <summary>It names no accuracy, or a worse one than the limit.</summary>
    Accuracy,

    /// <summary>From the point before it, it would need more speed than the limit.</summary>
    Speed,
}
