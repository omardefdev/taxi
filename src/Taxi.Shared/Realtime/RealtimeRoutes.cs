using Microsoft.AspNetCore.Http;
using Taxi.Shared.Panel;

namespace Taxi.Shared.Realtime;

/// <summary>Where the hubs are.</summary>
public static class RealtimeRoutes
{
    /// <summary>The hubs of the apps, and nothing else.</summary>
    public const string Prefix = "/hubs";

    public const string Rider = Prefix + "/rider";
    public const string Driver = Prefix + "/driver";

    /// <summary>Under the panel, because the cookie of the panel travels nowhere else.</summary>
    public const string Admin = PanelRoutes.Hub;

    /// <summary>The one method of a client. Its one argument is a <see cref="RealtimeEnvelope"/>.</summary>
    public const string ClientMethod = "ReceiveEvent";

    /// <summary>Whether a path belongs to the hubs of the apps.</summary>
    public static bool Contains(PathString path) => path.StartsWithSegments(Prefix, StringComparison.OrdinalIgnoreCase);
}
