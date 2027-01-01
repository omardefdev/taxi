using Taxi.Shared.Settings;

namespace Taxi.Modules.Tracking.Application;

/// <summary>
/// How the driver app records, keeps and sends its location, and how the server judges, writes, uses and keeps it (F-06
/// section 9, F-07 section 9, C-10 section 9, C-11 section 9, C-15 section 9). Only the driver app receives the settings of the first kind, and no
/// app one of the second. One is for the rider app alone: how old the place of a driver may be.
/// </summary>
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

    /// <summary>The rider app says that the signal is lost when the newest place of the driver is older (PLAN-25 section 3.9).</summary>
    private static readonly Setting<int> SignalLostSeconds =
        Setting.Number("cfg.tracking.signal_lost_s", 30, from: 10, to: 300, SettingReceivers.Rider);

    public static Setting<int> InTripSeconds { get; } =
        Setting.Number("cfg.tracking.interval_in_trip_s", 5, from: 2, to: 15, SettingReceivers.Driver);

    /// <summary>A driver is present for so long after the moment of his newest accepted point.</summary>
    public static Setting<int> PresenceSeconds { get; } =
        Setting.Number("cfg.tracking.presence_ttl_s", 60, from: 30, to: 300);

    /// <summary>A point with a worse accuracy is not accepted.</summary>
    public static Setting<int> MostAccuracyMetres { get; } =
        Setting.Number("cfg.tracking.max_accuracy_m", 50, from: 10, to: 500);

    /// <summary>A point that needs more speed from the one before it is not accepted.</summary>
    public static Setting<int> MostSpeedKmh { get; } =
        Setting.Number("cfg.tracking.max_speed_kmh", 160, from: 60, to: 300);

    /// <summary>The points that arrive within so long are written together.</summary>
    public static Setting<int> WriteSeconds { get; } =
        Setting.Number("cfg.tracking.write_batch_s", 1, from: 1, to: 5);

    /// <summary>Whether a mock location is refused.</summary>
    public static Setting<bool> BlocksMocks { get; } = Setting.Flag("cfg.security.mock_location_block", true);

    /// <summary>The way on the roads counts for a fare from this confidence of the route service on, in percent. It is read when a ride ends.</summary>
    public static Setting<int> LeastConfidence { get; } =
        Setting.Number("cfg.fare.match_confidence_min_pct", 50, from: 0, to: 100);

    /// <summary>A month of points becomes tracks when its last day ended more than so many days ago.</summary>
    public static Setting<int> CompactionDays { get; } =
        Setting.Number("cfg.retention.ping_compaction_days", 30, from: 7, to: 90);

    public static IReadOnlyList<Setting> All { get; } =
    [
        InTripSeconds, IdleShortestSeconds, IdleLongestSeconds, BatchPoints, QueueHours, SignalLostSeconds,
        PresenceSeconds, MostAccuracyMetres, MostSpeedKmh, WriteSeconds, BlocksMocks, LeastConfidence, CompactionDays,
    ];

    /// <summary>The second order keeps a driver present who stands still: his phone sends often enough for it.</summary>
    public static IReadOnlyList<SettingOrder> Orders { get; } =
        [SettingOrder.Of(IdleShortestSeconds, IdleLongestSeconds), SettingOrder.Of(IdleLongestSeconds, PresenceSeconds)];
}
