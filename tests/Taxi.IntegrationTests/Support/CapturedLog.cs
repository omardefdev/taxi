using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Console;

namespace Taxi.IntegrationTests.Support;

/// <summary>Keeps the lines that the host would write to its standard output, in the format of the host.</summary>
internal sealed class CapturedLog
{
    private readonly ConcurrentQueue<string> _lines = new();

    public IReadOnlyList<string> Lines => [.. _lines];

    public IReadOnlyList<JsonElement> Entries => [.. _lines.Select(line => JsonDocument.Parse(line).RootElement)];

    /// <summary>Listens to everything, also to what the settings of the server leave out.</summary>
    public void AddTo(IWebHostBuilder builder)
    {
        AddWithSettingsTo(builder);
        builder.ConfigureLogging(logging => logging
            .AddFilter<Provider>(null, LogLevel.Trace)
            .AddFilter<Provider>("Microsoft.AspNetCore", LogLevel.Trace)
            .AddFilter<Provider>("Microsoft.EntityFrameworkCore", LogLevel.Trace));
    }

    /// <summary>Listens to what the server really writes.</summary>
    public void AddWithSettingsTo(IWebHostBuilder builder) => builder.ConfigureLogging(logging =>
        logging.Services.AddSingleton<ILoggerProvider>(provider => new Provider(
            provider.GetServices<ConsoleFormatter>().Single(formatter => formatter.Name == "taxi-json"), _lines)));

    [ProviderAlias("Captured")]
    private sealed class Provider(ConsoleFormatter formatter, ConcurrentQueue<string> lines) : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) => new Logger(formatter, lines, categoryName);

        public void Dispose()
        {
        }
    }

    private sealed class Logger(ConsoleFormatter formatter, ConcurrentQueue<string> lines, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> message)
        {
            using var text = new StringWriter();
            formatter.Write(new LogEntry<TState>(logLevel, category, eventId, state, exception, message), null, text);
            // The console skips an entry for which the formatter wrote nothing.
            if (text.ToString() is { Length: > 0 } line)
            {
                lines.Enqueue(line);
            }
        }
    }
}
