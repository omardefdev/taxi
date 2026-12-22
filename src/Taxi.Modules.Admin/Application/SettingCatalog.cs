using Taxi.Shared.Settings;

namespace Taxi.Modules.Admin.Application;

/// <summary>Every setting that a module has declared.</summary>
internal sealed class SettingCatalog(IEnumerable<Setting> settings)
{
    /// <summary>By key. Fails when two modules declare the same one.</summary>
    public IReadOnlyDictionary<string, Setting> Settings { get; } =
        settings.ToDictionary(setting => setting.Key, StringComparer.Ordinal);
}
