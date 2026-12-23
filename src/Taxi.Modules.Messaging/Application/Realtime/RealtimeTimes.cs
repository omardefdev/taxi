namespace Taxi.Modules.Messaging.Application.Realtime;

/// <summary>The times and the limits of a connection. docs/DECISIONS.md gives the reasons.</summary>
internal static class RealtimeTimes
{
    /// <summary>How often each side sends a sign of life when it has nothing else to say.</summary>
    public static readonly TimeSpan SignOfLife = TimeSpan.FromSeconds(5);

    /// <summary>After this silence each side takes the connection for dead: three signs did not come.</summary>
    public static readonly TimeSpan DeadAfter = TimeSpan.FromSeconds(15);

    /// <summary>
    /// How often the server asks which sessions have ended. Together with the question itself it stays
    /// well inside the 30 seconds of PLAN-08 section 3.3.
    /// </summary>
    public static readonly TimeSpan SessionCheck = TimeSpan.FromSeconds(10);

    /// <summary>The open connections of one session of an app: the live one, and two that a bad network left behind.</summary>
    public const int ConnectionsOfApp = 3;

    /// <summary>The open connections of one session of the panel: one for each tab.</summary>
    public const int ConnectionsOfPanel = 10;

    /// <summary>
    /// The largest message of a client, in bytes. A client only names its protocol and sends signs of
    /// life, and neither needs 100.
    /// </summary>
    public const int LargestClientMessage = 256;
}
