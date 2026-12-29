using System.Globalization;
using System.Net;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Taxi.Modules.Messaging.Application;
using Taxi.Modules.Messaging.Application.Pushes;

namespace Taxi.Modules.Messaging.Api;

/// <summary>
/// <c>/dev/sms</c>: the messages of the test provider, where a developer and the team read a verification
/// code. The page is mapped in <c>Development</c>, and in <c>Staging</c>, where the proxy asks for the password
/// of the team before it (D-232). Elsewhere the path does not exist, and in <c>Production</c> it never does. The pushes
/// of the test provider stand below the messages, in a table of their own (PLAN-19 section 3.10).
/// </summary>
internal static class SmsPage
{
    public const string Path = "/dev/sms";

    public static void MapSmsPage(this IEndpointRouteBuilder endpoints)
    {
        var environment = endpoints.ServiceProvider.GetRequiredService<IHostEnvironment>();
        if (!environment.IsDevelopment() && !environment.IsStaging())
        {
            return;
        }

        endpoints.MapGet(Path, (HttpResponse response, ISentMessages messages, ISentPushes pushes) =>
            {
                response.Headers.CacheControl = "no-store";
                return TypedResults.Content(Write(messages.Newest, pushes.Newest), "text/html", Encoding.UTF8);
            })
            .ExcludeFromDescription();
    }

    private static string Write(IReadOnlyList<SentSms> messages, IReadOnlyList<SentPush> pushes)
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
            <h2>Pushes of the test provider</h2>
            <p>No phone got one. The newest is first.</p>
            <table>
            <tr><th>Time (UTC)</th><th>App</th><th>Kind</th><th>Text</th><th>Beside the text</th></tr>
            {{WriteRows(pushes)}}</table>
            </body>
            </html>
            """;
    }

    /// <summary>A push has no number, so whoever looks for the code of a number passes over these rows.</summary>
    private static string WriteRows(IReadOnlyList<SentPush> pushes)
    {
        var rows = new StringBuilder();
        foreach (var sent in pushes)
        {
            var push = sent.Message;
            var beside = string.Join(", ", new[]
            {
                $"notification {push.NotificationId}",
                push.TripId is { } trip ? $"trip {trip}" : null,
                push.OfferId is { } offer ? $"offer {offer}" : null,
                $"channel {push.Channel}",
                $"name {push.Name}",
                string.Create(CultureInfo.InvariantCulture, $"until {push.EndsAt.UtcDateTime:HH:mm:ss}"),
            }.OfType<string>());
            rows.Append(
                CultureInfo.InvariantCulture,
                $"""
                <tr class="push"><td>{sent.At.UtcDateTime:HH:mm:ss}</td><td>{push.Reader}</td><td>{WebUtility.HtmlEncode(push.Kind)}</td><td dir="auto">{WebUtility.HtmlEncode(push.Text)}</td><td>{WebUtility.HtmlEncode(beside)}</td></tr>

                """);
        }

        return rows.ToString();
    }
}
