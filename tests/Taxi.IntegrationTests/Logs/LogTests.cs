using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Api;

namespace Taxi.IntegrationTests.Logs;

public sealed class LogTests : IAsyncDisposable
{
    private const string Phone = "963944123412";
    private const string RequestLine = "Taxi.Host.Logs.RequestLogMiddleware";

    private readonly CapturedLog _log = new();
    private readonly TaxiHost _host;

    public LogTests() => _host = new(TaxiHost.NoDatabase, builder =>
    {
        ProbeModule.AddTo(builder, Map);
        DefaultSettings.AddTo(builder);
        _log.AddTo(builder);
    });

    [Fact]
    public async Task Every_entry_is_one_json_object_on_one_line()
    {
        using var client = _host.CreateClient();
        await client.AskAsync("/api/v1/public/crash");

        Assert.NotEmpty(_log.Lines);
        Assert.All(_log.Lines, line =>
        {
            Assert.Equal(line.Length - 1, line.IndexOf('\n', StringComparison.Ordinal));
            var entry = JsonDocument.Parse(line).RootElement;
            Assert.Equal(JsonValueKind.Object, entry.ValueKind);
            Assert.All(["time", "level", "category", "message"], name => Assert.True(entry.TryGetProperty(name, out _)));
            Assert.Matches(@"^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d\.\d{3}Z$", Text(entry, "time"));
        });
    }

    [Fact]
    public async Task Every_line_of_a_request_has_the_trace_of_its_problem_document()
    {
        using var client = _host.CreateClient();

        var answer = await client.AskAsync("/api/v1/public/crash");

        var lines = _log.Entries.Where(entry => Text(entry, "traceId") == answer.Member("traceId")).ToList();
        Assert.Contains(lines, entry => Text(entry, "message") == "from the endpoint");
        Assert.Contains(lines, entry => Text(entry, "category") == RequestLine);
        var failure = Assert.Single(lines, entry => Text(entry, "level") == "Error");
        Assert.Contains("the inside", Text(failure, "exception"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_request_has_one_line_with_its_template_its_result_and_its_app()
    {
        using var client = _host.CreateClient();

        await client.AskAsync("/api/v1/trips/42/note?q=1", [.. Http.RiderApp, ("Accept-Language", "en")]);

        var line = Assert.Single(_log.Entries, entry => Text(entry, "category") == RequestLine);
        var data = line.GetProperty("data");
        Assert.InRange(data.GetProperty("durationMs").GetInt64(), 0, 60_000);
        Assert.Equal(
            "GET /api/v1/trips/{id}/note 200 rider 1.0.0 android en",
            string.Join(' ', ((string[])["method", "route", "status", "app", "appVersion", "platform", "language"])
                .Select(name => data.GetProperty(name).ToString())));
    }

    [Fact]
    public async Task A_path_that_does_not_exist_is_not_repeated_in_the_line()
    {
        using var client = _host.CreateClient();

        await client.AskAsync("/api/v1/riders/" + Phone);

        var line = Assert.Single(_log.Entries, entry => Text(entry, "category") == RequestLine);
        Assert.Equal("none", line.GetProperty("data").GetProperty("route").GetString());
        Assert.DoesNotContain(Phone, line.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/api/v1/public/note?phone=%2B" + Phone)]
    [InlineData("/api/v1/public/crash?phone=" + Phone)]
    [InlineData("/api/v1/public/number?value=" + Phone + "x")]
    [InlineData("/health?phone=" + Phone)]
    public async Task A_phone_number_in_the_query_string_is_in_no_line(string path)
    {
        using var client = _host.CreateClient();

        await client.AskAsync(path);

        Assert.Single(_log.Entries, entry => Text(entry, "category") == RequestLine);
        Assert.All(_log.Lines, line => Assert.DoesNotContain(Phone, line, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("/api/v1/public/note")]
    [InlineData("/api/v1/public/note-typed")]
    public async Task A_phone_number_in_the_body_is_in_no_line(string path)
    {
        using var client = _host.CreateClient();
        using var content = JsonContent.Create(new { seats = Phone + "x" });

        await client.SendAsync(HttpMethod.Post, path, content);

        Assert.All(_log.Lines, line => Assert.DoesNotContain(Phone, line, StringComparison.Ordinal));
    }

    /// <summary>The real process, because the captured lines above do not pass the console.</summary>
    [Fact]
    public async Task The_process_writes_its_lines_to_the_standard_output()
    {
        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            WorkingDirectory = AppContext.BaseDirectory,
        };
        start.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "Taxi.Host.dll"));
        start.ArgumentList.Add("migrate");
        start.ArgumentList.Add("--ConnectionStrings:Taxi=" + TaxiHost.NoDatabase);
        using var process = Process.Start(start)!;

        var output = await process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        var errors = await process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);

        Assert.Equal("", errors);
        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => JsonDocument.Parse(line).RootElement).ToList();
        Assert.Contains(lines, line => Text(line, "message") == "The migration failed");
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private static string? Text(JsonElement entry, string name) =>
        entry.TryGetProperty(name, out var value) ? value.GetString() : null;

    private static void Map(IEndpointRouteBuilder endpoints)
    {
        var api = endpoints.MapApi();
        api.MapGet("/public/crash", IResult (ILogger<LogTests> logger) =>
        {
#pragma warning disable CA1848, CA1873 // One line of a test.
            logger.LogInformation("from the endpoint");
#pragma warning restore CA1848, CA1873
            throw new InvalidOperationException("the inside\nin two lines");
        });
        api.MapGet("/public/note", () => TypedResults.Ok());
        api.MapGet("/public/number", (int value) => TypedResults.Ok(value));
        api.MapGet("/trips/{id}/note", (string id) => TypedResults.Ok(id));
        api.MapPost("/public/note", () => TypedResults.Ok());
        api.MapPost("/public/note-typed", (Note note) => TypedResults.Ok(note));
    }

    private sealed record Note(int Seats);
}
