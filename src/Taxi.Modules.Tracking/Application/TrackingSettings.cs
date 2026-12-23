using Taxi.Shared.Settings;

namespace Taxi.Modules.Tracking.Application;

/// <summary>How the driver app records, keeps and sends its location (F-06 section 9, F-07 section 9). Only that app receives them.</summary>
internal static class TrackingSettings
{
    /// <summary>The most points of one batch, whatever <see cref="BatchPoints"/> says at the moment.</summary>
    public const int MostPoints = 500;

    private static readonly Setting<int> IdleShortestSeconds =
        Setting.Number("cfg.tracking.interval_idle_min_s", 15, from: 5, to: 60, SettingReceivers.Driver);

    private static readonly Setting<int> IdleLongestSeconds =
        Setting.Number("cfg.tracking.interval_idle_max_s", 30, from: 10, to: 120, SettingReceivers.Driver);

    private static readonly Setting<int> BatchPoints =
        Setting.Number("cfg.tracking.batch_max_points", 100, from: 10, to: MostPoints, SettingReceivers.Driver);

    /// <summary>How long the phone keeps a point that it could not send.</summary>
    private static readonly Setting<int> QueueHours =
        Setting.Number("cfg.tracking.queue_max_h", 24, from: 1, to: 72, SettingReceivers.Driver);

    public static Setting<int> InTripSeconds { get; } =
        Setting.Number("cfg.tracking.interval_in_trip_s", 5, from: 2, to: 15, SettingReceivers.Driver);

    public static IReadOnlyList<Setting> All { get; } =
        [InTripSeconds, IdleShortestSeconds, IdleLongestSeconds, BatchPoints, QueueHours];

    public static IReadOnlyList<SettingOrder> Orders { get; } = [SettingOrder.Of(IdleShortestSeconds, IdleLongestSeconds)];
}
