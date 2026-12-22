using Microsoft.Extensions.Logging.Console;

namespace Taxi.Host.Logs;

/// <summary>The one output of the log: JSON lines on the standard output, and no outside service.</summary>
internal static class LogServices
{
    public static void AddJsonLines(this ILoggingBuilder logging)
    {
        logging.ClearProviders();
        logging.AddConsole(console => console.FormatterName = JsonLineFormatter.FormatterName);
        logging.AddConsoleFormatter<JsonLineFormatter, ConsoleFormatterOptions>();
    }
}
