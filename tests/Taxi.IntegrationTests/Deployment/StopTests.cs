using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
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
            using var second = new HttpClient { BaseAddress = client.BaseAddress };
            return await Record.ExceptionAsync(() => AskAsync(second, "/health")) is HttpRequestException;
        });
        Assert.False(open.IsCompleted);
        Assert.False(lifetime.ApplicationStopped.IsCancellationRequested);
        goOn.SetResult();

        Assert.Equal((HttpStatusCode.OK, "to the end"), await open.WaitAsync(Cancellation));
        await WaitAsync(() => Task.FromResult(lifetime.ApplicationStopped.IsCancellationRequested));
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
        Assert.Equal(1, await HostCommands.AskReadyAsync(["ready", Port(without)]));
        // Nobody listens there.
        Assert.Equal(1, await HostCommands.AskReadyAsync(["ready", "1"]));
        Assert.Equal((1, "Usage: ready [<port>]"), await FailureOfAsync("ready", "now"));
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
}
