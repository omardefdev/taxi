using Taxi.Shared.Panel;

namespace Taxi.Host.Panel;

/// <summary>Puts the headers of PLAN-06 section 3.6 on every answer of the panel, also on an error and on a redirect.</summary>
internal sealed class PanelHeadersMiddleware(RequestDelegate next)
{
    // No script at all, a style only from this server, and no form that sends somewhere else.
    private const string ContentPolicy =
        "default-src 'none'; style-src 'self'; form-action 'self'; base-uri 'none'; frame-ancestors 'none'";

    public Task InvokeAsync(HttpContext context)
    {
        if (PanelRoutes.Contains(context.Request.Path))
        {
            // At the last moment, because an error clears the headers that came before it.
            context.Response.OnStarting(Write, context.Response.Headers);
        }

        return next(context);
    }

    private static Task Write(object state)
    {
        var headers = (IHeaderDictionary)state;
        headers.ContentSecurityPolicy = ContentPolicy;
        headers.XFrameOptions = "DENY";
        headers.XContentTypeOptions = "nosniff";
        headers["Referrer-Policy"] = "no-referrer";
        headers.CacheControl = "no-store";
        return Task.CompletedTask;
    }
}
