using System.Diagnostics;
using System.IO.Pipelines;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Taxi.Host;
using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.Deployment;

/// <summary>AC-13-d: the end of a server, and how its container asks whether it is ready. On a real port.</summary>
public sealed class StopTests(PostgresServer server)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task On_the_signal_the_server_ends_its_open_requests_and_then_itself()
    {
        var begun = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var goOn = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var host = new TaxiHost(TaxiHost.NoDatabase, builder => ProbeModule.AddTo(builder, endpoints => endpoints.MapGet("/probe", async () =>
        {
            begun.SetResult();
            await goOn.Task;
            return "to the end";
        })));
        host.UseKestrel(0);
        host.StartServer();
        using var client = new HttpClient { BaseAddress = AddressOf(host) };
        var lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();
        var open = AskAsync(client, "/probe");
        await begun.Task.WaitAsync(Cancellation);

        // The signal of a stop does exactly this.
        lifetime.StopApplication();
        await WaitAsync(async () =>
        {
            // A connection that arrives while the port closes can stay without an answer for many seconds, and the
            // open request has only twenty. So such a question ends, and the next one is asked. Windows needs two
            // seconds to say that nobody listens, and the limit is above that.
            using var second = new HttpClient { BaseAddress = client.BaseAddress, Timeout = TimeSpan.FromSeconds(5) };
            return await Record.ExceptionAsync(() => AskAsync(second, "/health")) is HttpRequestException;
        });
        Assert.False(open.IsCompleted);
        Assert.False(lifetime.ApplicationStopped.IsCancellationRequested);
        goOn.SetResult();

        Assert.Equal((HttpStatusCode.OK, "to the end"), await open.WaitAsync(Cancellation));
        await WaitAsync(() => Task.FromResult(lifetime.ApplicationStopped.IsCancellationRequested));
    }

    [Fact]
    public async Task A_request_whose_body_is_still_on_its_way_is_told_to_come_again()
    {
        var body = new WatchedBody();
        await using var host = new TaxiHost(TaxiHost.NoDatabase, builder =>
        {
            DefaultSettings.AddTo(builder);
            builder.ConfigureServices(services => services.AddSingleton<IStartupFilter>(body));
        });
        host.UseKestrel(0);
        host.StartServer();
        var address = AddressOf(host);
        using var client = new TcpClient();
        await client.ConnectAsync(address.Host, address.Port, Cancellation);
        await using var line = client.GetStream();
        var headers = string.Join("\r\n", Http.RiderApp.Select(header => $"{header.Name}: {header.Value}"));
        await line.WriteAsync(Encoding.ASCII.GetBytes(
            $"POST /api/v1/auth/otp/request HTTP/1.1\r\nHost: localhost\r\n{headers}\r\nContent-Type: application/json\r\nContent-Length: 100\r\n\r\n{{\"phone\": \"+9639"),
            Cancellation);
        // The server has read a part of a value and waits for the rest. Then the library ends the reading when the
        // stop begins. Before the reading begins it does not, and the server would wait as long as it has time.
        await body.Waiting.WaitAsync(Cancellation);

        host.Services.GetRequiredService<IHostApplicationLifetime>().StopApplication();

        // Until the end of the document. What becomes of the connection is the business of the library.
        var answer = "";
        var part = new byte[4096];
        while (!answer.EndsWith("}\r\n0\r\n\r\n", StringComparison.Ordinal))
        {
            var count = await line.ReadAsync(part, Cancellation);
            Assert.True(count > 0, "The connection ended early: " + answer);
            answer += Encoding.UTF8.GetString(part, 0, count);
        }

        Assert.StartsWith("HTTP/1.1 503 ", answer, StringComparison.Ordinal);
        Assert.Contains("\"code\":\"common.temporarily_unavailable\"", answer, StringComparison.Ordinal);
        Assert.Contains("Retry-After: ", answer, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_request_that_does_not_end_has_twenty_seconds()
    {
        await using var host = new TaxiHost(TaxiHost.NoDatabase);

        Assert.Equal(TimeSpan.FromSeconds(20), host.Services.GetRequiredService<IOptions<HostOptions>>().Value.ShutdownTimeout);
    }

    [Fact]
    public async Task The_command_ready_says_with_its_exit_code_whether_the_server_beside_it_is_ready()
    {
        await using var without = new TaxiHost(TaxiHost.NoDatabase);
        without.UseKestrel(0);
        without.StartServer();
        await using var with = new TaxiHost(await server.CreateDatabaseAsync());
        with.UseKestrel(0);
        with.StartServer();

        Assert.Equal(0, await HostCommands.AskReadyAsync(["ready", Port(with)]));
        Assert.Equal(1, await HostCommands.AskReadyAsync(["ready", Port(without)], TimeSpan.Zero));
        // Nobody listens there.
        Assert.Equal(1, await HostCommands.AskReadyAsync(["ready", "1"], TimeSpan.Zero));
        Assert.Equal((1, "Usage: ready [<port>]"), await FailureOfAsync("ready", "now"));
    }

    [Fact]
    public async Task The_command_ready_waits_for_a_server_that_still_starts()
    {
        await using var elsewhere = new TaxiHost(TaxiHost.NoDatabase);
        elsewhere.UseKestrel(0);
        elsewhere.StartServer();
        var port = AddressOf(elsewhere).Port;

        // A server that answers and is not ready, and then a ready one in its place.
        var asked = HostCommands.AskReadyAsync(["ready", Port(elsewhere)], TimeSpan.FromMinutes(1));
        await Task.Delay(TimeSpan.FromMilliseconds(500), Cancellation);
        Assert.False(asked.IsCompleted);
        await elsewhere.DisposeAsync();
        await using var ready = new TaxiHost(await server.CreateDatabaseAsync());
        ready.UseKestrel(port);
        ready.StartServer();

        Assert.Equal(0, await asked);
    }

    private static async Task<(int ExitCode, string Errors)> FailureOfAsync(params string[] arguments)
    {
        var (exitCode, _, errors) = await HostProcess.RunAsync(arguments);
        return (exitCode, errors.Trim());
    }

    private static async Task<(HttpStatusCode Status, string Text)> AskAsync(HttpClient client, string path)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path) { Headers = { Host = "localhost" } };
        using var answer = await client.SendAsync(request, Cancellation);
        return (answer.StatusCode, await answer.Content.ReadAsStringAsync(Cancellation));
    }

    private static Uri AddressOf(TaxiHost host) => new(host.Services.GetRequiredService<IServer>()
        .Features.Get<IServerAddressesFeature>()!.Addresses.First().Replace("[::]", "127.0.0.1", StringComparison.Ordinal));

    private static string Port(TaxiHost host) => AddressOf(host).Port.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static async Task WaitAsync(Func<Task<bool>> isTrue)
    {
        var clock = Stopwatch.StartNew();
        while (!await isTrue())
        {
            Assert.True(clock.Elapsed < TimeSpan.FromSeconds(15), "It took too long.");
            await Task.Delay(20, Cancellation);
        }
    }

    /// <summary>Says when the server has read what is there of a body and waits for more.</summary>
    private sealed class WatchedBody : IStartupFilter
    {
        private readonly TaskCompletionSource _waiting = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Waiting => _waiting.Task;

        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use(async (context, rest) =>
            {
                context.Features.Set<IRequestBodyPipeFeature>(new Body(new Pipe(context.Request.BodyReader, () => _waiting.TrySetResult())));
                await rest(context);
            });
            next(app);
        };

        private sealed record Body(PipeReader Reader) : IRequestBodyPipeFeature;

        private sealed class Pipe(PipeReader inner, Action waiting) : PipeReader
        {
            private bool _hasRead;

            public override async ValueTask<ReadResult> ReadAsync(CancellationToken cancellationToken = default)
            {
                var read = inner.ReadAsync(cancellationToken);
                if (_hasRead && !read.IsCompleted)
                {
                    waiting();
                }

                var result = await read;
                _hasRead = true;
                return result;
            }

            public override bool TryRead(out ReadResult result) => inner.TryRead(out result);

            public override void AdvanceTo(SequencePosition consumed) => inner.AdvanceTo(consumed);

            public override void AdvanceTo(SequencePosition consumed, SequencePosition examined) => inner.AdvanceTo(consumed, examined);

            public override void CancelPendingRead() => inner.CancelPendingRead();

            public override void Complete(Exception? exception = null) => inner.Complete(exception);
        }
    }
}
