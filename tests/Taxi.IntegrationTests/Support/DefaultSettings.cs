using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Shared.Settings;

namespace Taxi.IntegrationTests.Support;

/// <summary>Every setting has its default. For a test that calls a path of the apps without a database.</summary>
internal sealed class DefaultSettings : ISettings
{
    public ValueTask<T> GetAsync<T>(Setting<T> setting, SettingScope scope, CancellationToken cancellationToken) =>
        ValueTask.FromResult(setting.Default);

    public static void AddTo(IWebHostBuilder builder) =>
        builder.ConfigureServices(services => services.AddSingleton<ISettings, DefaultSettings>());
}
