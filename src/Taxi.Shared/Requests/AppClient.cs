namespace Taxi.Shared.Requests;

/// <summary>The two apps. In the header <c>X-App</c>: <c>rider</c> and <c>driver</c>.</summary>
public enum AppKind
{
    Rider,
    Driver,
}

/// <summary>Where an app runs. In the header <c>X-App-Platform</c>: <c>android</c>, <c>ios</c> and <c>web</c>.</summary>
public enum AppPlatform
{
    Android,
    Ios,
    Web,
}

/// <summary>The app that sent a request, as its three headers say.</summary>
public sealed record AppClient(AppKind App, AppVersion Version, AppPlatform Platform);

/// <summary>The names of the headers, and of the values in them.</summary>
public static class AppHeaders
{
    public const string App = "X-App";
    public const string Version = "X-App-Version";
    public const string Platform = "X-App-Platform";

    /// <summary>The name of an app in a header.</summary>
    public static string NameOf(AppKind app) => app switch
    {
        AppKind.Rider => "rider",
        AppKind.Driver => "driver",
        _ => throw new ArgumentOutOfRangeException(nameof(app)),
    };

    /// <summary>The name of a platform in a header and in the scope of a setting.</summary>
    public static string NameOf(AppPlatform platform) => platform switch
    {
        AppPlatform.Android => "android",
        AppPlatform.Ios => "ios",
        AppPlatform.Web => "web",
        _ => throw new ArgumentOutOfRangeException(nameof(platform)),
    };
}
