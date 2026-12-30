using System.Collections.Frozen;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Taxi.Modules.Admin.Application;
using Taxi.Shared.Settings;

namespace Taxi.Modules.Admin.Infrastructure;

/// <summary>
/// All stored values in memory. The first question reads them. While the database is away, the
/// last known values stay in use.
/// </summary>
internal sealed partial class SettingCache(IServiceScopeFactory scopes, ILogger<SettingCache> logger)
    : ISettings, ISettingCache, IDisposable
{
    // One at a time, so that an older answer of the database never replaces a newer one.
    private readonly SemaphoreSlim _reading = new(1);

    private volatile FrozenDictionary<(string Key, string Scope), string>? _values;

    public async ValueTask<T> GetAsync<T>(Setting<T> setting, SettingScope scope, CancellationToken cancellationToken) =>
        setting.Read(await GetTextAsync(setting, scope, cancellationToken));

    public async ValueTask<string> GetTextAsync(Setting setting, SettingScope scope, CancellationToken cancellationToken)
    {
        if (!setting.Scopes.Contains(scope))
        {
            throw new ArgumentException($"{setting.Key} has no value for {scope}.", nameof(scope));
        }

        if (_values is null)
        {
            await RefreshAsync(cancellationToken);
        }

        if (!_values!.TryGetValue((setting.Key, scope.Name), out var text))
        {
            return setting.DefaultText;
        }

        // This version of the server can have a name that must be in a list, and that no list of before has.
        text = setting.Complete(text);
        if (setting.Check(text) is null)
        {
            return text;
        }

        // A new version of the server can have narrower limits than the one that stored the value.
        LogOutsideLimits(logger, setting.Key, scope.Name);
        return setting.DefaultText;
    }

    public async Task RefreshAsync(CancellationToken cancellationToken)
    {
        await _reading.WaitAsync(cancellationToken);
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var stored = await scope.ServiceProvider.GetRequiredService<AdminDbContext>().Settings
                .AsNoTracking().ToListAsync(cancellationToken);
            _values = stored.ToFrozenDictionary(row => (row.Key, row.Scope), row => row.Value);
        }
        finally
        {
            _reading.Release();
        }
    }

    public void Dispose() => _reading.Dispose();

    [LoggerMessage(Level = LogLevel.Warning, Message = "The stored value of {Key} for {Scope} is outside its limits. The default is used")]
    private static partial void LogOutsideLimits(ILogger logger, string key, string scope);
}

/// <summary>How often a server looks for changes that another one made.</summary>
internal sealed class SettingCacheOptions
{
    /// <summary>The rule is one minute. The half leaves room for a slow answer.</summary>
    public TimeSpan RefreshInterval { get; set; } = TimeSpan.FromSeconds(30);
}

/// <summary>Reads the values again and again, for the changes of the other servers.</summary>
internal sealed partial class SettingRefresher(
    ISettingCache cache, IOptions<SettingCacheOptions> options, TimeProvider clock, ILogger<SettingRefresher> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(options.Value.RefreshInterval, clock, stoppingToken);
            try
            {
                await cache.RefreshAsync(stoppingToken);
            }
#pragma warning disable CA1031 // The last known values stay in use, and the next round tries again.
            catch (Exception failure) when (!stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                LogNotRefreshed(logger, failure);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The settings could not be read again")]
    private static partial void LogNotRefreshed(ILogger logger, Exception failure);
}
