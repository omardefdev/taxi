using Taxi.Shared.Settings;

namespace Taxi.Modules.Trips.Application;

/// <summary>
/// The settings of a request and the ones that a trip keeps from its request on (F-05 section 9, F-07 section 9,
/// F-08 section 9, F-09 section 9). No app receives one: the answer of a trip says what an app needs.
/// </summary>
internal static class TripSettings
{
    /// <summary>So many open trips a rider may have.</summary>
    public static Setting<int> MostOpen { get; } = Setting.Number("cfg.trip.max_active_per_rider", 1, from: 1, to: 5);

    /// <summary>So many trips a rider may create within 60 minutes.</summary>
    public static Setting<int> MostInAnHour { get; } = Setting.Number("cfg.security.trip_requests_per_h", 10, from: 1, to: 100);

    /// <summary>So close to the pickup point the driver has arrived. A trip keeps it.</summary>
    public static Setting<int> ArrivalRadiusMetres { get; } = Setting.Number("cfg.trip.arrival_radius_m", 150, from: 30, to: 1000);

    /// <summary>So long the driver waits before he reports that the rider did not come. A trip keeps it.</summary>
    public static Setting<int> NoShowWaitMinutes { get; } = Setting.Number("cfg.trip.no_show_wait_min", 10, from: 1, to: 60);

    /// <summary>After so long without a confirmed payment staff should look at a trip. A trip keeps it.</summary>
    public static Setting<int> PaymentAttentionMinutes { get; } = Setting.Number("cfg.trip.attention_payment_min", 15, from: 1, to: 120);

    /// <summary>After so long without a point of its driver staff should look at a trip. A trip keeps it.</summary>
    public static Setting<int> SignalAttentionMinutes { get; } = Setting.Number("cfg.trip.attention_no_signal_min", 5, from: 1, to: 60);

    /// <summary>So many digits a trip code has. A trip keeps it.</summary>
    public static Setting<int> CodeLength { get; } = Setting.Number("cfg.trip.code_length", 4, from: 4, to: 6);

    /// <summary>So many wrong codes a driver may type before the code is locked. A trip keeps it.</summary>
    public static Setting<int> CodeMostAttempts { get; } = Setting.Number("cfg.trip.code_max_attempts", 5, from: 3, to: 10);

    /// <summary>So long after its completion a rider may rate a trip. A trip keeps it.</summary>
    public static Setting<int> RatingWindowHours { get; } = Setting.Number("cfg.trip.rating_window_h", 72, from: 1, to: 720);

    /// <summary>A final fare that is farther from the estimated one, in percent of it, is told to staff (C-15 BR-6). It is read when a ride ends.</summary>
    public static Setting<int> FareDifferencePercent { get; } = Setting.Number("cfg.fare.difference_alert_pct", 30, from: 5, to: 200);

    public static IReadOnlyList<Setting> All { get; } =
    [
        MostOpen, MostInAnHour, ArrivalRadiusMetres, NoShowWaitMinutes, PaymentAttentionMinutes, SignalAttentionMinutes,
        CodeLength, CodeMostAttempts, RatingWindowHours, FareDifferencePercent,
    ];
}
