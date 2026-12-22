using Taxi.Shared.Requests;

namespace Taxi.Shared.Settings;

/// <summary>What a stored value is valid for: <c>global</c>, or one platform such as <c>platform:android</c>.</summary>
public sealed record SettingScope
{
    private SettingScope(string name) => Name = name;

    /// <summary>The whole system.</summary>
    public static SettingScope Global { get; } = new("global");

    /// <summary>The name, as it is stored.</summary>
    public string Name { get; }

    /// <summary>One platform.</summary>
    public static SettingScope Of(AppPlatform platform) => new("platform:" + AppHeaders.NameOf(platform));

    public override string ToString() => Name;
}
