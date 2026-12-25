using Taxi.Shared.Settings;

namespace Taxi.Modules.Catalog.Application;

/// <summary>The settings of the search on the map (F-03 section 9), and the one of the service area (F-15 section 9).</summary>
internal static class CatalogSettings
{
    /// <summary>So many letters and digits a text needs. The rider app asks only from this length on.</summary>
    public static Setting<int> SearchMinChars { get; } =
        Setting.Number("cfg.maps.search_min_chars", 2, from: 1, to: 5, SettingReceivers.Rider);

    /// <summary>The most places of one answer.</summary>
    public static Setting<int> SearchResults { get; } = Setting.Number("cfg.maps.search_results", 10, from: 3, to: 20);

    /// <summary>On: a trip starts only inside an active zone. Off: it may start everywhere.</summary>
    public static Setting<bool> ServiceAreaRequired { get; } = Setting.Flag("cfg.maps.service_area_required", true);

    public static IReadOnlyList<Setting> All { get; } = [SearchMinChars, SearchResults, ServiceAreaRequired];
}
