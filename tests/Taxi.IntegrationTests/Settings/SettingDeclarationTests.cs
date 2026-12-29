using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Settings;

namespace Taxi.IntegrationTests.Settings;

/// <summary>The declared settings against docs/spec/06-settings.md.</summary>
public sealed partial class SettingDeclarationTests : IDisposable
{
    private readonly TaxiHost _host = new(TaxiHost.NoDatabase);

    private static string Specification { get; } = Repository.Read("docs/spec/06-settings.md");

    private IReadOnlyList<Setting> Declared => [.. _host.Services.GetServices<Setting>()];

    [Fact]
    public void Every_declared_setting_is_in_the_specification_with_its_default_and_its_scope()
    {
        var rows = SettingRow().Matches(Specification)
            .Select(row => $"{row.Groups["key"].Value} = {DefaultIn(row.Groups["default"].Value)}, {ScopeIn(row.Groups["scope"].Value)}")
            .ToHashSet(StringComparer.Ordinal);

        Assert.NotEmpty(Declared);
        Assert.Empty(Declared
            .Select(setting => $"{setting.Key} = {setting.DefaultText}, {(setting.PerPlatform ? "per platform" : "global")}")
            .Except(rows, StringComparer.Ordinal));
    }

    [Fact]
    public void Every_feature_flag_of_the_specification_is_declared()
    {
        Assert.Equal(
            SettingRow().Matches(Specification).Select(row => row.Groups["key"].Value)
                .Where(key => key.StartsWith("cfg.feature.", StringComparison.Ordinal)).Order(StringComparer.Ordinal),
            Declared.Where(setting => setting.IsFeatureFlag).Select(setting => setting.Key).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void The_limits_of_the_specification_are_those_of_the_declared_settings()
    {
        var rows = LimitRow().Matches(Specification)
            .SelectMany(row => Key().Matches(row.Groups["keys"].Value), (row, key) => (Key: key.Value, Allowed: row.Groups["allowed"].Value))
            .ToDictionary(row => row.Key, row => row.Allowed, StringComparer.Ordinal);

        Assert.Equal(
            Declared.Where(setting => !setting.IsFeatureFlag).Select(setting => setting.Key).Order(StringComparer.Ordinal),
            rows.Keys.Order(StringComparer.Ordinal));
        Assert.All(
            Declared.Where(setting => setting.Limits is not null),
            setting => Assert.Equal($"{setting.Limits!.Value.From} to {setting.Limits.Value.To}{OrderOf(setting)}", rows[setting.Key]));

        string OrderOf(Setting setting) => string.Concat(_host.Services.GetServices<SettingOrder>()
            .Where(order => order.Upper == setting).Select(order => $", and not below `{order.Lower.Key}`"));
    }

    public void Dispose() => _host.Dispose();

    /// <summary>The file writes an empty value as "empty, so …", because an empty cell would look like a mistake.</summary>
    private static string DefaultIn(string cell) =>
        cell.StartsWith("empty,", StringComparison.Ordinal) ? "" : cell.Trim('`');

    /// <summary>"per code", "per number", "per account", "per rider" and "per trip" say what a limit counts. The limit itself is one value for the whole system.</summary>
    private static string ScopeIn(string cell) => cell is "per code" or "per number" or "per account" or "per rider" or "per trip" ? "global" : cell;

    [GeneratedRegex(
        @"^\| `(?<key>cfg\.[a-z0-9_.]+)` \| (?<default>[^|]+) \| [^|]+ \| (?<scope>[^|]+) \|",
        RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex SettingRow();

    [GeneratedRegex(@"^\| (?<allowed>[^`|][^|]*) \| (?<keys>`cfg\.[^|]+) \|\r?$", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex LimitRow();

    [GeneratedRegex(@"cfg\.[a-z0-9_.]+", RegexOptions.CultureInvariant)]
    private static partial Regex Key();
}
