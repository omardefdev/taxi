using Taxi.Shared.Events;

namespace Taxi.Shared.Settings;

/// <summary>
/// A setting has another value, so every server reads it again. The entry of the audit log (C-12 BR-8)
/// is not written from this event: the service that changes the setting records it, with its author.
/// </summary>
/// <param name="Key">The key of the setting.</param>
/// <param name="Scope">What the value is valid for.</param>
/// <param name="Before">The value before. When nothing was stored, it is the default.</param>
/// <param name="After">The value now.</param>
public sealed record SettingChanged(string Key, string Scope, string Before, string After) : IDomainEvent
{
    public static string EventName => "admin.setting.changed.v1";
}
