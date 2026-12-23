using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Console;
using Taxi.Host.Requests;

namespace Taxi.Host.Logs;

/// <summary>
/// Writes each log entry as one JSON object on one line, with the trace of the running request or
/// event. Scopes are left out on purpose: the framework puts the path of the request into them.
/// </summary>
internal sealed class JsonLineFormatter(TimeProvider clock) : ConsoleFormatter(FormatterName)
{
    public const string FormatterName = "taxi-json";

    // It writes the address of a request with its query string. RequestLogMiddleware replaces it. The
    // entry stops here, at the only way out, because a setting of the log can overrule a filter.
    private const string AddressCategory = "Microsoft.AspNetCore.Hosting.Diagnostics";

    // Below Information, the framework writes addresses, cookies and the values of a form. The address
    // of a setup link is a secret, and so are a password and a code.
    private const string FrameworkCategories = "Microsoft.AspNetCore.";

    private const string Template = "{OriginalFormat}";

    // Arabic stays readable. Line breaks and quotes are still escaped.
    private static readonly JsonWriterOptions Options = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public override void Write<TState>(
        in LogEntry<TState> logEntry,
        IExternalScopeProvider? scopeProvider,
        TextWriter textWriter)
    {
        if (IsAboutContent(logEntry.Category, logEntry.LogLevel))
        {
            return;
        }

        using var line = new MemoryStream();
        using (var json = new Utf8JsonWriter(line, Options))
        {
            json.WriteStartObject();
            json.WriteString("time", clock.GetUtcNow().UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture));
            json.WriteString("level", logEntry.LogLevel.ToString());
            json.WriteString("category", logEntry.Category);
            if (TraceIds.Current is { } trace)
            {
                json.WriteString("traceId", trace);
            }

            json.WriteString("message", logEntry.Formatter(logEntry.State, logEntry.Exception));
            WriteData(json, logEntry.State);
            if (logEntry.Exception is not null)
            {
                json.WriteString("exception", logEntry.Exception.ToString());
            }

            json.WriteEndObject();
        }

        textWriter.Write(Encoding.UTF8.GetString(line.GetBuffer(), 0, (int)line.Length));
        textWriter.Write('\n');
    }

    private static bool IsAboutContent(string category, LogLevel level) =>
        category == AddressCategory
            ? level < LogLevel.Warning
            : level < LogLevel.Information && category.StartsWith(FrameworkCategories, StringComparison.Ordinal);

    /// <summary>The named values of the message, so that a search does not have to read the text.</summary>
    private static void WriteData<TState>(Utf8JsonWriter json, TState state)
    {
        if (state is not IReadOnlyList<KeyValuePair<string, object?>> values || values.All(value => value.Key == Template))
        {
            return;
        }

        json.WriteStartObject("data");
        foreach (var (name, value) in values)
        {
            if (name == Template)
            {
                continue;
            }

            json.WritePropertyName(JsonNamingPolicy.CamelCase.ConvertName(name));
            switch (value)
            {
                case null:
                    json.WriteNullValue();
                    break;
                case bool flag:
                    json.WriteBooleanValue(flag);
                    break;
                case int or long:
                    json.WriteNumberValue(Convert.ToInt64(value, CultureInfo.InvariantCulture));
                    break;
                default:
                    json.WriteStringValue(Convert.ToString(value, CultureInfo.InvariantCulture));
                    break;
            }
        }

        json.WriteEndObject();
    }
}
