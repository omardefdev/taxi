using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;

namespace Taxi.Host.Deployment;

/// <summary>Whom the server believes about the client, and under which name it answers.</summary>
internal static class EntranceServices
{
    public static void AddPublicEntrance(this IServiceCollection services)
    {
        services.AddSingleton(provider => PublicEntrance.Read(
            provider.GetRequiredService<IConfiguration>(), provider.GetRequiredService<IHostEnvironment>()));
        services.AddSingleton<IConfigureOptions<ForwardedHeadersOptions>, BelieveTheProxy>();
    }

    /// <summary>The first steps of the pipeline. Everything after them sees the client and not the proxy.</summary>
    public static void UsePublicEntrance(this IApplicationBuilder app)
    {
        app.UseForwardedHeaders();
        app.UseMiddleware<PublicNameMiddleware>();
    }

    /// <summary>One hop, from the address of the setting. It stands after the switch of the framework that believes everybody.</summary>
    private sealed class BelieveTheProxy(PublicEntrance entrance) : IConfigureOptions<ForwardedHeadersOptions>
    {
        public void Configure(ForwardedHeadersOptions options)
        {
            options.ForwardedHeaders = ForwardedHeaders.None;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
            if (entrance.Proxy is { } proxy)
            {
                options.ForwardedHeaders =
                    ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
                options.ForwardLimit = 1;
                options.KnownProxies.Add(proxy);
            }
        }
    }
}

/// <summary>
/// Refuses a request that names another host. A link and a comparison of origins may then trust the name
/// of a request. What the environment asks of itself at <c>/health</c> has no public name.
/// </summary>
internal sealed class PublicNameMiddleware(RequestDelegate next, PublicEntrance entrance)
{
    public Task InvokeAsync(HttpContext context)
    {
        if (entrance.IsNamedBy(context.Request.Host) || context.Request.Path.StartsWithSegments(HealthEndpoints.Path, StringComparison.Ordinal))
        {
            return next(context);
        }

        context.Response.StatusCode = StatusCodes.Status421MisdirectedRequest;
        return Task.CompletedTask;
    }
}
