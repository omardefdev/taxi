using Taxi.Modules.Dispatch.Domain;
using Taxi.Shared.Settings;

namespace Taxi.Modules.Dispatch.Application;

/// <summary>
/// The settings of the search for a driver (C-02 section 9). A search reads all of them at its start and keeps them, so
/// a change counts for the searches that begin after it. No app receives one.
/// </summary>
internal static class DispatchSettings
{
    /// <summary>A search begins with this radius.</summary>
    public static Setting<int> InitialRadiusKm { get; } = Setting.Number("cfg.dispatch.initial_radius_km", 2, from: 1, to: 20);

    /// <summary>So long a driver has to answer an offer.</summary>
    public static Setting<int> OfferSeconds { get; } = Setting.Number("cfg.dispatch.offer_timeout_s", 15, from: 5, to: 60);

    /// <summary>So many open offers a trip has at most in the mode <c>Broadcast</c>.</summary>
    public static Setting<int> BroadcastSize { get; } = Setting.Number("cfg.dispatch.broadcast_size", 5, from: 1, to: 20);

    /// <summary>After so long a search ends without a driver.</summary>
    public static Setting<int> SearchSeconds { get; } = Setting.Number("cfg.dispatch.search_timeout_s", 180, from: 30, to: 900);

    /// <summary>So many times the radius grows.</summary>
    public static Setting<int> RadiusWidenings { get; } = Setting.Number("cfg.dispatch.radius_widenings", 2, from: 0, to: 5);

    /// <summary>The radius grows by this factor.</summary>
    public static Setting<int> RadiusFactor { get; } = Setting.Number("cfg.dispatch.radius_factor", 2, from: 1, to: 4);

    /// <summary>After so long a search in the mode <c>Manual</c> ends without a driver.</summary>
    public static Setting<int> ManualSearchSeconds { get; } = Setting.Number("cfg.dispatch.manual_search_timeout_s", 600, from: 60, to: 3600);

    public static IReadOnlyList<Setting> All { get; } =
        [InitialRadiusKm, OfferSeconds, BroadcastSize, SearchSeconds, RadiusWidenings, RadiusFactor, ManualSearchSeconds];

    /// <summary>An offer never outlives its search.</summary>
    public static IReadOnlyList<SettingOrder> Orders { get; } = [SettingOrder.Of(OfferSeconds, SearchSeconds)];

    /// <summary>The seven values as they are now.</summary>
    public static async Task<SearchTerms> ReadAsync(ISettings settings, CancellationToken cancellationToken) => new(
        await settings.GetAsync(InitialRadiusKm, cancellationToken),
        await settings.GetAsync(OfferSeconds, cancellationToken),
        await settings.GetAsync(BroadcastSize, cancellationToken),
        await settings.GetAsync(SearchSeconds, cancellationToken),
        await settings.GetAsync(RadiusWidenings, cancellationToken),
        await settings.GetAsync(RadiusFactor, cancellationToken),
        await settings.GetAsync(ManualSearchSeconds, cancellationToken));
}
