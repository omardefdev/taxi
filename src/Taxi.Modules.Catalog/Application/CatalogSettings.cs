using Taxi.Shared.Settings;

namespace Taxi.Modules.Catalog.Application;

/// <summary>The settings of the search on the map (F-03 section 9).</summary>
internal static class CatalogSettings
{
    /// <summary>So many letters and digits a text needs. The rider app asks only from this length on.</summary>
    public static Setting<int> SearchMinChars { get; } =
        Setting.Number("cfg.maps.search_min_chars", 2, from: 1, to: 5, SettingReceivers.Rider);

    /// <summary>The most places of one answer.</summary>
    public static Setting<int> SearchResults { get; } = Setting.Number("cfg.maps.search_results", 10, from: 3, to: 20);

    public static IReadOnlyList<Setting> All { get; } = [SearchMinChars, SearchResults];
}
