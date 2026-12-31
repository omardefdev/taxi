using Taxi.Shared.Settings;

namespace Taxi.Modules.Identity.Application;

/// <summary>The setting of the saved addresses (F-03 section 9). No app receives it: the refusal names the limit.</summary>
internal static class AddressSettings
{
    /// <summary>How many addresses a rider keeps at most. A lower value removes nothing.</summary>
    public static Setting<int> Most { get; } = Setting.Number("cfg.maps.saved_addresses_max", 20, from: 1, to: 50);

    public static IReadOnlyList<Setting> All { get; } = [Most];
}
