namespace Taxi.Shared.Settings;

/// <summary>The settings of the way in which the server takes requests, for every module.</summary>
public static class RequestSettings
{
    /// <summary>So many hours the first answer to a request with a key is kept (conventions, section 7).</summary>
    public static Setting<int> IdempotencyHours { get; } = Setting.Number("cfg.security.idempotency_ttl_h", 24, from: 1, to: 72);

    public static IReadOnlyList<Setting> All { get; } = [IdempotencyHours];
}
