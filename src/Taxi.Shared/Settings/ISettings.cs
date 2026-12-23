using Microsoft.Extensions.DependencyInjection;

namespace Taxi.Shared.Settings;

/// <summary>
/// Reads the settings. The values are in memory: a change is used at once by the server that made
/// it, and by every other one within one minute. A trip that has started keeps the values that it
/// stored, so read a setting when something begins.
/// </summary>
public interface ISettings
{
    /// <summary>The value for the whole system.</summary>
    ValueTask<T> GetAsync<T>(Setting<T> setting, CancellationToken cancellationToken) =>
        GetAsync(setting, SettingScope.Global, cancellationToken);

    /// <summary>The value of one scope. While nothing is stored, it is the default of the declaration.</summary>
    ValueTask<T> GetAsync<T>(Setting<T> setting, SettingScope scope, CancellationToken cancellationToken);
}

/// <summary>How a module makes its settings known.</summary>
public static class SettingRegistration
{
    /// <summary>Adds the declarations of a module. Only a declared setting can be changed or sent to an app.</summary>
    public static IServiceCollection AddSettings(this IServiceCollection services, params IReadOnlyList<Setting> settings)
    {
        foreach (var setting in settings)
        {
            services.AddSingleton(setting);
        }

        return services;
    }

    /// <summary>Adds the pairs of settings of a module of which one is never above the other.</summary>
    public static IServiceCollection AddSettingOrders(this IServiceCollection services, params IReadOnlyList<SettingOrder> orders)
    {
        foreach (var order in orders)
        {
            services.AddSingleton(order);
        }

        return services;
    }
}
