using Taxi.Host.Errors;
using Taxi.Host.Panel;
using Taxi.Shared.Json;
using Taxi.Shared.Requests;
using Taxi.Shared.Settings;

namespace Taxi.Host.Requests;

/// <summary>What every request needs: its context, its errors and the rules of JSON.</summary>
internal static class RequestServices
{
    public static void AddRequests(this IServiceCollection services)
    {
        services.AddScoped<RequestContext>();
        services.AddScoped<IRequestContext>(provider => provider.GetRequiredService<RequestContext>());
        services.AddSingleton<ProblemWriter>();
        services.AddSingleton<PanelErrorWriter>();
        services.AddSettings(RequestSettings.All);
        services.ConfigureHttpJsonOptions(options => JsonRules.Apply(options.SerializerOptions));

        // A body that cannot be read becomes an exception in every environment, and ErrorMiddleware answers it.
        services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
    }
}
