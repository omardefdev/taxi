using Microsoft.AspNetCore.Builder;
using static Taxi.Shared.Settings.SettingReceivers;

namespace Taxi.Shared.Settings;

/// <summary>
/// Every flag of docs/spec/06-settings.md. A flag hides a feature in the apps, and the server
/// refuses its requests. An app receives the flags of the features that it has a screen for.
/// </summary>
public static class FeatureFlags
{
    public static Setting<bool> Push { get; } = Setting.Flag("cfg.feature.push", true, BothApps);

    public static Setting<bool> ElectronicPayment { get; } = Setting.Flag("cfg.feature.electronic_payment", false, Rider);

    public static Setting<bool> Tipping { get; } = Setting.Flag("cfg.feature.tipping", false, Rider);

    public static Setting<bool> Coupons { get; } = Setting.Flag("cfg.feature.coupons", false, Rider);

    public static Setting<bool> GiftCards { get; } = Setting.Flag("cfg.feature.gift_cards", false, Rider);

    public static Setting<bool> DriverEarnings { get; } = Setting.Flag("cfg.feature.driver_earnings", false, Driver);

    public static Setting<bool> ScheduledBooking { get; } = Setting.Flag("cfg.feature.scheduled_booking", false, Rider);

    public static Setting<bool> RoundTrip { get; } = Setting.Flag("cfg.feature.round_trip", false, BothApps);

    public static Setting<bool> MultiStop { get; } = Setting.Flag("cfg.feature.multi_stop", false, BothApps);

    public static Setting<bool> PaidWaiting { get; } = Setting.Flag("cfg.feature.paid_waiting", false, BothApps);

    public static Setting<bool> RidePreferences { get; } = Setting.Flag("cfg.feature.ride_preferences", false, Rider);

    public static Setting<bool> FavoriteDriver { get; } = Setting.Flag("cfg.feature.favorite_driver", false, Rider);

    public static Setting<bool> RiderRating { get; } = Setting.Flag("cfg.feature.rider_rating", false, Driver);

    public static Setting<bool> TripSharing { get; } = Setting.Flag("cfg.feature.trip_sharing", false, Rider);

    public static Setting<bool> Chat { get; } = Setting.Flag("cfg.feature.chat", false, BothApps);

    public static Setting<bool> Sos { get; } = Setting.Flag("cfg.feature.sos", false, Rider);

    public static Setting<bool> DistanceFilter { get; } = Setting.Flag("cfg.feature.distance_filter", false, Driver);

    public static Setting<bool> Announcements { get; } = Setting.Flag("cfg.feature.announcements", false, BothApps);

    public static Setting<bool> RiderWeb { get; } = Setting.Flag("cfg.feature.rider_web", false, Rider);

    public static IReadOnlyList<Setting> All { get; } =
    [
        Push, ElectronicPayment, Tipping, Coupons, GiftCards, DriverEarnings, ScheduledBooking, RoundTrip, MultiStop,
        PaidWaiting, RidePreferences, FavoriteDriver, RiderRating, TripSharing, Chat, Sos, DistanceFilter, Announcements,
        RiderWeb,
    ];

    /// <summary>
    /// Refuses the requests of an endpoint, or of a group, with <c>common.feature_disabled</c>
    /// while the flag is off. With several flags every one has to be on.
    /// </summary>
    public static TBuilder RequireFeature<TBuilder>(this TBuilder endpoints, Setting<bool> flag)
        where TBuilder : IEndpointConventionBuilder => endpoints.WithMetadata(new RequiredFeature(flag));
}

/// <summary>The mark of an endpoint that belongs to a feature.</summary>
public sealed record RequiredFeature(Setting<bool> Flag);
