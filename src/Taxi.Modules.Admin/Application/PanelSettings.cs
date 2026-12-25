using Taxi.Shared.Settings;

namespace Taxi.Modules.Admin.Application;

/// <summary>The settings of the pages of the panel (F-16 section 9).</summary>
internal static class PanelSettings
{
    /// <summary>The most rows on one page of a list.</summary>
    public static Setting<int> PageSize { get; } = Setting.Number("cfg.admin.page_size", 25, from: 10, to: 100);

    public static IReadOnlyList<Setting> All { get; } = [PageSize];
}
