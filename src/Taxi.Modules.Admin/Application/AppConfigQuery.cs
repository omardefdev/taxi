using System.Text.Json.Serialization;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;
using Taxi.Shared.Settings;

namespace Taxi.Modules.Admin.Application;

/// <summary>What an app needs to know when it starts, and again from time to time.</summary>
internal sealed record AppConfig
{
    /// <summary>The oldest version of this app that the server accepts on this platform.</summary>
    public required string MinimumVersion { get; init; }

    /// <summary>Whether the app is older. It then shows the update screen and nothing else.</summary>
    public required bool UpdateRequired { get; init; }

    /// <summary>Where the newest version is. Left out while no address is set.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? DownloadUrl { get; init; }

    /// <summary>The values of the settings by their key, as text. The app ignores a key that it does not know.</summary>
    public required IReadOnlyDictionary<string, string> Settings { get; init; }

    /// <summary>The feature flags by their key. The app ignores a flag that it does not know.</summary>
    public required IReadOnlyDictionary<string, bool> Flags { get; init; }

    /// <summary>
    /// Where the map is and how it opens, the same for both apps. The server always sends it. Only a copy
    /// that a phone kept from before has none, and then the app shows no map until the next answer.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AppMap? Map { get; init; }
}

/// <summary>What an app needs to show the map.</summary>
internal sealed record AppMap
{
    /// <summary>
    /// The address of the map service, without a slash at its end. The style of a language is
    /// <c>&lt;address&gt;/style/taxi-ar</c> or <c>&lt;address&gt;/style/taxi-en</c>.
    /// </summary>
    public required string Address { get; init; }

    /// <summary>The place in the middle of the first view.</summary>
    public required GeoPoint FirstPlace { get; init; }

    /// <summary>The zoom of the first view.</summary>
    public required double FirstZoom { get; init; }
}

/// <summary>Collects the settings of one app. Only a declaration with this receiver is sent (BR-2).</summary>
internal sealed class AppConfigQuery(SettingCatalog catalog, ISettings settings, ISettingCache cache, ClientMap map, FirstView view)
{
    public async Task<AppConfig> GetAsync(AppClient app, CancellationToken cancellationToken)
    {
        var receiver = app.App == AppKind.Rider ? SettingReceivers.Rider : SettingReceivers.Driver;
        var values = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var flags = new SortedDictionary<string, bool>(StringComparer.Ordinal);
        foreach (var setting in catalog.Settings.Values.Where(setting => setting.SentTo.HasFlag(receiver)))
        {
            var scope = setting.ScopeFor(app.Platform);
            if (setting is Setting<bool> { IsFeatureFlag: true } flag)
            {
                flags[flag.Key] = await settings.GetAsync(flag, scope, cancellationToken);
            }
            else
            {
                values[setting.Key] = await cache.GetTextAsync(setting, scope, cancellationToken);
            }
        }

        var update = await settings.GetAppUpdateAsync(app, cancellationToken);
        return new()
        {
            MinimumVersion = update.MinimumVersion.ToString(),
            UpdateRequired = update.Required,
            DownloadUrl = update.DownloadUrl,
            Settings = values,
            Flags = flags,
            Map = new() { Address = map.Address, FirstPlace = await view.GetPlaceAsync(cancellationToken), FirstZoom = view.Zoom },
        };
    }
}
