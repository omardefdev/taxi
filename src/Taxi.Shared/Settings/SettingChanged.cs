using Taxi.Shared.Events;

namespace Taxi.Shared.Settings;

/// <summary>A setting has another value. The audit log is written from this event (C-12 BR-8).</summary>
/// <param name="Key">The key of the setting.</param>
/// <param name="Scope">What the value is valid for.</param>
/// <param name="Before">The value before. When nothing was stored, it is the default.</param>
/// <param name="After">The value now.</param>
public sealed record SettingChanged(string Key, string Scope, string Before, string After) : IDomainEvent
{
    public static string EventName => "admin.setting.changed.v1";
}
