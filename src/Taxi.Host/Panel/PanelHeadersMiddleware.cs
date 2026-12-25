using Taxi.Shared.Maps;
using Taxi.Shared.Panel;

namespace Taxi.Host.Panel;

/// <summary>Puts the headers of PLAN-06 section 3.6 on every answer of the panel, also on an error and on a redirect.</summary>
internal sealed class PanelHeadersMiddleware(RequestDelegate next, ClientMap map)
{
    // No script at all, a style only from this server, and no form that sends somewhere else.
    private const string ContentPolicy =
        "default-src 'none'; style-src 'self'; form-action 'self'; base-uri 'none'; frame-ancestors 'none'";

    // What a map needs beside that, and nothing more (PLAN-12 section 3.8). The slash at the end makes the
    // address the beginning of a path. A worker needs no word of its own, because it follows the scripts.
    private readonly string _policyWithMap = $"{ContentPolicy}; script-src 'self'; connect-src {map.Address}/; img-src data:";

    public Task InvokeAsync(HttpContext context)
    {
        if (PanelRoutes.Contains(context.Request.Path))
        {
            // At the last moment, because an error clears the headers that came before it.
            context.Response.OnStarting(Write, context);
        }

        return next(context);
    }

    private Task Write(object state)
    {
        var context = (HttpContext)state;
        // An error answers with a page of its own, also at an address with a mark.
        var status = context.Response.StatusCode;
        var marks = status == StatusCodes.Status200OK ? context.GetEndpoint()?.Metadata : null;
        var showsItself = marks is not null
            || (status is StatusCodes.Status400BadRequest or StatusCodes.Status409Conflict && FormShownAgain.IsSaid(context));
        var hasMap = showsItself && context.GetEndpoint()?.Metadata.GetMetadata<ShowsMapAttribute>() is not null;
        var headers = context.Response.Headers;
        headers.ContentSecurityPolicy = hasMap ? _policyWithMap : ContentPolicy;
        headers.XFrameOptions = "DENY";
        headers.XContentTypeOptions = "nosniff";
        headers["Referrer-Policy"] = "no-referrer";
        headers.CacheControl = marks?.GetMetadata<KeptByBrowser>() is null ? "no-store" : "public, max-age=31536000, immutable";
        return Task.CompletedTask;
    }
}
