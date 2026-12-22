using System.Globalization;
using System.Net;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Taxi.Modules.Messaging.Application;

namespace Taxi.Modules.Messaging.Api;

/// <summary>
/// <c>/dev/sms</c>: the messages of the test provider, where a developer reads a verification code.
/// The page is mapped in <c>Development</c> only. Elsewhere the path does not exist.
/// </summary>
internal static class SmsPage
{
    public const string Path = "/dev/sms";

    public static void MapSmsPage(this IEndpointRouteBuilder endpoints)
    {
        if (!endpoints.ServiceProvider.GetRequiredService<IHostEnvironment>().IsDevelopment())
        {
            return;
        }

        endpoints.MapGet(Path, (HttpResponse response, ISentMessages messages) =>
            {
                response.Headers.CacheControl = "no-store";
                return TypedResults.Content(Write(messages.Newest), "text/html", Encoding.UTF8);
            })
            .ExcludeFromDescription();
    }

    private static string Write(IReadOnlyList<SentSms> messages)
    {
        var rows = new StringBuilder();
        foreach (var sent in messages)
        {
            rows.Append(
                CultureInfo.InvariantCulture,
                $"""
                <tr><td>{sent.At.UtcDateTime:HH:mm:ss}</td><td>{WebUtility.HtmlEncode(sent.Message.To.Value)}</td><td>{WebUtility.HtmlEncode(sent.Message.Kind)}</td><td dir="auto">{WebUtility.HtmlEncode(sent.Message.Text)}</td></tr>

                """);
        }

        return $$"""
            <!DOCTYPE html>
            <html lang="en">
            <head>
            <meta charset="utf-8">
            <meta http-equiv="refresh" content="3">
            <title>SMS of the test provider</title>
            <style>
            body { font-family: sans-serif; margin: 2rem; }
            table { border-collapse: collapse; }
            th, td { border: 1px solid #bbb; padding: 0.4rem 0.8rem; text-align: start; }
            </style>
            </head>
            <body>
            <h1>SMS of the test provider</h1>
            <p>Nothing was sent. The newest message is first. The page reads itself again every 3 seconds.</p>
            <table>
            <tr><th>Time (UTC)</th><th>To</th><th>Kind</th><th>Text</th></tr>
            {{rows}}</table>
            </body>
            </html>
            """;
    }
}
