using System.Text.RegularExpressions;
using Taxi.Shared.Settings;

namespace Taxi.Modules.Identity.Application;

/// <summary>The settings of the sign-in (F-01 section 9, F-17 section 9). An app receives the two that its first screen needs.</summary>
internal static partial class AuthSettings
{
    /// <summary>The limits of the length are also those of the codes that a person can type.</summary>
    public const int ShortestCode = 6;
    public const int LongestCode = 8;

    /// <summary>How the numbers begin that may sign in: the code of the country, and one to three digits more.</summary>
    public static Setting<string> PhonePrefix { get; } =
        Setting.Text("cfg.auth.phone_prefix", "+9639", PrefixForm(), SettingReceivers.BothApps);

    public static Setting<int> CodeLength { get; } =
        Setting.Number("cfg.auth.otp_length", 6, ShortestCode, LongestCode, SettingReceivers.BothApps);

    public static Setting<int> CodeSeconds { get; } = Setting.Number("cfg.auth.otp_ttl_s", 120, from: 60, to: 600);

    public static Setting<int> CodeAttempts { get; } = Setting.Number("cfg.auth.otp_max_attempts", 5, from: 3, to: 10);

    public static Setting<int> MessagesInWindow { get; } = Setting.Number("cfg.auth.otp_max_sends", 3, from: 1, to: 10);

    public static Setting<int> WindowMinutes { get; } = Setting.Number("cfg.auth.otp_send_window_min", 10, from: 5, to: 1440);

    public static Setting<int> AccessTokenMinutes { get; } = Setting.Number("cfg.auth.access_token_min", 15, from: 5, to: 60);

    public static Setting<int> RefreshTokenDays { get; } = Setting.Number("cfg.auth.refresh_token_days", 30, from: 1, to: 90);

    /// <summary>How many failed attempts in a row lock an account of staff.</summary>
    public static Setting<int> StaffAttempts { get; } = Setting.Number("cfg.auth.staff_lockout_attempts", 5, from: 3, to: 10);

    public static Setting<int> StaffLockMinutes { get; } = Setting.Number("cfg.auth.staff_lockout_min", 15, from: 5, to: 1440);

    /// <summary>How long a session of the panel lives without a request.</summary>
    public static Setting<int> StaffIdleMinutes { get; } = Setting.Number("cfg.auth.staff_idle_min", 30, from: 5, to: 120);

    public static IReadOnlyList<Setting> All { get; } =
    [
        PhonePrefix, CodeLength, CodeSeconds, CodeAttempts, MessagesInWindow, WindowMinutes, AccessTokenMinutes, RefreshTokenDays,
        StaffAttempts, StaffLockMinutes, StaffIdleMinutes,
    ];

    [GeneratedRegex(@"\A\+963[1-9][0-9]{0,2}\z", RegexOptions.CultureInvariant)]
    private static partial Regex PrefixForm();
}
