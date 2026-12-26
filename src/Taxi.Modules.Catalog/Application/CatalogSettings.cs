using System.Text.RegularExpressions;
using Taxi.Shared.Settings;

namespace Taxi.Modules.Catalog.Application;

/// <summary>
/// The settings of the search on the map (F-03 section 9), the one of the service area (F-15 section 9), and
/// the ones of the fares (F-04 section 9).
/// </summary>
internal static partial class CatalogSettings
{
    /// <summary>So many letters and digits a text needs. The rider app asks only from this length on.</summary>
    public static Setting<int> SearchMinChars { get; } =
        Setting.Number("cfg.maps.search_min_chars", 2, from: 1, to: 5, SettingReceivers.Rider);

    /// <summary>The most places of one answer.</summary>
    public static Setting<int> SearchResults { get; } = Setting.Number("cfg.maps.search_results", 10, from: 3, to: 20);

    /// <summary>On: a trip starts only inside an active zone. Off: it may start everywhere.</summary>
    public static Setting<bool> ServiceAreaRequired { get; } = Setting.Flag("cfg.maps.service_area_required", true);

    /// <summary>The currency of a new version of a fare rule. A version keeps the one that it got.</summary>
    public static Setting<string> FareCurrency { get; } = Setting.Text("cfg.fare.currency", "SYP", CurrencyForm());

    /// <summary>What the form of a new version offers. A version may have a unit with decimals.</summary>
    public static Setting<int> FareRounding { get; } = Setting.Number("cfg.fare.rounding_unit", 1, from: 1, to: 10_000);

    /// <summary>So many minutes an estimate is valid.</summary>
    public static Setting<int> EstimateMinutes { get; } = Setting.Number("cfg.fare.estimate_ttl_min", 10, from: 1, to: 60);

    public static IReadOnlyList<Setting> All { get; } =
        [SearchMinChars, SearchResults, ServiceAreaRequired, FareCurrency, FareRounding, EstimateMinutes];

    [GeneratedRegex(@"\A[A-Z]{3}\z", RegexOptions.CultureInvariant)]
    private static partial Regex CurrencyForm();
}
