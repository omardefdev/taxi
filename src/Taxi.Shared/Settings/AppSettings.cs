using Taxi.Shared.Requests;

namespace Taxi.Shared.Settings;

/// <summary>The settings of the two apps that the server itself uses or sends (C-12).</summary>
public static class AppSettings
{
    private static readonly AppVersion First = new(1, 0, 0);
    private static readonly AppVersion LowestVersion = new(0, 0, 0);
    private static readonly AppVersion HighestVersion = new(999_999, 999_999, 999_999);

    private static readonly Setting<AppVersion> MinVersionRider = Setting.VersionPerPlatform("cfg.app.min_version_rider", First);
    private static readonly Setting<AppVersion> MinVersionDriver = Setting.VersionPerPlatform("cfg.app.min_version_driver", First);
    private static readonly Setting<AppVersion> LatestVersionRider = Setting.VersionPerPlatform("cfg.app.latest_version_rider", First);
    private static readonly Setting<AppVersion> LatestVersionDriver = Setting.VersionPerPlatform("cfg.app.latest_version_driver", First);
    private static readonly Setting<string> DownloadUrlRider = Setting.WebAddressPerPlatform("cfg.app.download_url_rider");
    private static readonly Setting<string> DownloadUrlDriver = Setting.WebAddressPerPlatform("cfg.app.download_url_driver");

    /// <summary>How often an app asks again for its settings.</summary>
    public static Setting<int> ConfigRefreshMinutes { get; } =
        Setting.Number("cfg.app.config_refresh_min", 60, from: 5, to: 1440, SettingReceivers.BothApps);

    /// <summary>
    /// How often an app reads a state again while the realtime channel is lost. The upper limit keeps
    /// N-08: a change is visible within 10 seconds, whatever a person enters.
    /// </summary>
    public static Setting<int> PollIntervalSeconds { get; } =
        Setting.Number("cfg.app.poll_interval_s", 5, from: 2, to: 10, SettingReceivers.BothApps);

    /// <summary>The number behind the help button. Empty hides the button.</summary>
    public static Setting<string> SupportPhone { get; } = Setting.Phone("cfg.app.support_phone", SettingReceivers.BothApps);

    public static IReadOnlyList<Setting> All { get; } =
    [
        MinVersionRider, MinVersionDriver, LatestVersionRider, LatestVersionDriver, DownloadUrlRider, DownloadUrlDriver,
        ConfigRefreshMinutes, PollIntervalSeconds, SupportPhone,
    ];

    /// <summary>C-12 BR-7: the minimum version of an app is never above its newest released one.</summary>
    public static IReadOnlyList<SettingOrder> Orders { get; } =
    [
        SettingOrder.Of(MinVersionRider, LatestVersionRider, LowestVersion, HighestVersion),
        SettingOrder.Of(MinVersionDriver, LatestVersionDriver, LowestVersion, HighestVersion),
    ];

    /// <summary>The oldest version of an app that the server accepts.</summary>
    public static Setting<AppVersion> MinimumVersionOf(AppKind app) => Of(app, MinVersionRider, MinVersionDriver);

    /// <summary>Where a person finds the newest version of an app.</summary>
    public static Setting<string> DownloadUrlOf(AppKind app) => Of(app, DownloadUrlRider, DownloadUrlDriver);

    /// <summary>What the server demands of an app: its minimum version, and where to find a newer one.</summary>
    public static async ValueTask<AppUpdate> GetAppUpdateAsync(
        this ISettings settings, AppClient app, CancellationToken cancellationToken)
    {
        var scope = SettingScope.Of(app.Platform);
        var minimum = await settings.GetAsync(MinimumVersionOf(app.App), scope, cancellationToken);
        var address = await settings.GetAsync(DownloadUrlOf(app.App), scope, cancellationToken);
        return new(minimum, app.Version < minimum, address.Length == 0 ? null : address);
    }

    private static Setting<T> Of<T>(AppKind app, Setting<T> rider, Setting<T> driver) => app switch
    {
        AppKind.Rider => rider,
        AppKind.Driver => driver,
        _ => throw new ArgumentOutOfRangeException(nameof(app)),
    };
}

/// <param name="MinimumVersion">The oldest version that still works.</param>
/// <param name="Required">Whether the app is older.</param>
/// <param name="DownloadUrl">Null while no address is set.</param>
public sealed record AppUpdate(AppVersion MinimumVersion, bool Required, string? DownloadUrl);
