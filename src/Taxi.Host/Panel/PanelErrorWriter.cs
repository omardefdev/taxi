using System.Text;
using Taxi.Host.Errors;
using Taxi.Host.Requests;
using Taxi.Shared.Errors;
using Taxi.Shared.Panel;

namespace Taxi.Host.Panel;

/// <summary>Shows a failure in the panel as a page. When not even that page can be made, it writes a plain one.</summary>
internal sealed partial class PanelErrorWriter(ILogger<PanelErrorWriter> logger) : IErrorWriter
{
    public async Task WriteAsync(HttpContext context, AppException failure)
    {
        var trace = TraceIds.Current ?? context.TraceIdentifier;
        FormShownAgain.TakeBack(context);
        try
        {
            await context.RequestServices.GetRequiredService<IPanelErrorPage>().WriteAsync(context, failure, trace);
        }
#pragma warning disable CA1031 // The page needs the keys of the panel, and they can be what is broken.
        catch (Exception second) when (!context.Response.HasStarted)
#pragma warning restore CA1031
        {
            LogNoPage(logger, second);
            context.Response.Clear();
            await WritePlainAsync(context, failure.Error, trace);
        }
    }

    /// <summary>In both languages, and without anything that could fail.</summary>
    private static Task WritePlainAsync(HttpContext context, ErrorCode error, string trace)
    {
        var page = $"""
            <!DOCTYPE html>
            <html lang="ar" dir="rtl">
            <head><meta charset="utf-8"><title>{error.Title.Arabic}</title></head>
            <body>
            <h1>{error.Title.Arabic}</h1><p>{error.Detail.Arabic}</p>
            <div lang="en" dir="ltr"><h1>{error.Title.English}</h1><p>{error.Detail.English}</p></div>
            <p><code>{trace}</code></p>
            </body>
            </html>

            """;
        context.Response.StatusCode = error.Status;
        context.Response.ContentType = "text/html; charset=utf-8";
        return context.Response.WriteAsync(page, Encoding.UTF8, context.RequestAborted);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The error page of the panel could not be made")]
    private static partial void LogNoPage(ILogger logger, Exception failure);
}
