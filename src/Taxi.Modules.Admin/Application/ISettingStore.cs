using Taxi.Modules.Admin.Domain;
using Taxi.Shared.Settings;

namespace Taxi.Modules.Admin.Application;

/// <summary>Where the values are kept.</summary>
internal interface ISettingStore
{
    /// <summary>
    /// Runs one change while no other change of a setting runs. The step gets all stored values
    /// and returns the one that it changed or made. That value and the events of the step are
    /// saved together. When the step throws, nothing is saved.
    /// </summary>
    Task ChangeAsync(Func<IReadOnlyList<StoredSetting>, StoredSetting> step, CancellationToken cancellationToken);
}

/// <summary>The values in the memory of this server.</summary>
internal interface ISettingCache
{
    /// <summary>The text of a value, or the default while nothing is stored.</summary>
    ValueTask<string> GetTextAsync(Setting setting, SettingScope scope, CancellationToken cancellationToken);

    /// <summary>Reads all values again.</summary>
    Task RefreshAsync(CancellationToken cancellationToken);
}
