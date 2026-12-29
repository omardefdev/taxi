using Microsoft.AspNetCore.Http;

namespace Taxi.Shared.Panel;

/// <summary>The addresses of the panel that more than one place needs.</summary>
public static class PanelRoutes
{
    /// <summary>Everything under this path is the panel, and nothing else is.</summary>
    public const string Prefix = "/admin";

    public const string Home = Prefix;
    public const string SignIn = Prefix + "/sign-in";
    public const string SignOut = Prefix + "/sign-out";
    public const string Setup = Prefix + "/setup/{token}";
    public const string AccessDenied = Prefix + "/access-denied";

    /// <summary>Takes the choice of the language switch.</summary>
    public const string Language = Prefix + "/language";

    /// <summary>The hub of the panel, which a page opens by itself.</summary>
    public const string Hub = Prefix + "/hub";

    /// <summary>The style of the pages.</summary>
    public const string Style = Prefix + "/panel.css";

    /// <summary>The map, until PLAN-31 brings the live one.</summary>
    public const string Map = Prefix + "/map";

    /// <summary>
    /// A file that a page with a map loads. The folder has the version of the file in its name, so what
    /// stands under one address never changes, and a browser keeps it.
    /// </summary>
    public const string File = Prefix + "/files/{folder}/{name}";

    /// <summary>The service types, S-A-11.</summary>
    public const string ServiceTypes = Prefix + "/service-types";

    /// <summary>The vehicle types, S-A-09.</summary>
    public const string VehicleTypes = Prefix + "/vehicle-types";

    /// <summary>The vehicles, S-A-09.</summary>
    public const string Vehicles = Prefix + "/vehicles";

    /// <summary>The zones, S-A-12.</summary>
    public const string Zones = Prefix + "/zones";

    /// <summary>The fare rules with their versions, S-A-13.</summary>
    public const string FareRules = Prefix + "/fare-rules";

    /// <summary>The places of the company, S-A-14.</summary>
    public const string Places = Prefix + "/places";

    /// <summary>The texts of the notifications, one half of S-A-24.</summary>
    public const string NotificationTexts = Prefix + "/messages/texts";

    public static bool Contains(PathString path) => path.StartsWithSegments(Prefix, StringComparison.OrdinalIgnoreCase);
}

/// <summary>The cookies of the panel, by their names. The first two are also the names of their schemes.</summary>
public static class PanelCookies
{
    /// <summary>Names the session that the server keeps.</summary>
    public const string Session = "taxi-panel";

    /// <summary>Holds a <see cref="Staff.StaffProof"/> between two forms, for a few minutes.</summary>
    public const string Step = "taxi-panel-step";

    /// <summary>One half of the token against forged requests. The other half is in each form.</summary>
    public const string Form = "taxi-panel-form";

    /// <summary>The language of the pages before the sign-in.</summary>
    public const string Language = "taxi-panel-language";
}
