using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using Docker.DotNet.Models;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using StackExchange.Redis;

namespace Taxi.IntegrationTests.Support;

/// <summary>
/// One container with the fast store: the image of compose.dev.yaml with the settings of store/valkey.conf. Its
/// password is made at its start, and the store gets the hash alone, as in an environment.
/// </summary>
public sealed class StoreContainer : IAsyncDisposable
{
    private const string Port = "6379/tcp";

    private readonly string _password = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
    private readonly IContainer _container;

    private StoreContainer(string[] options)
    {
        // A container that stops and starts again would get another port. A test does that, so it chooses one.
        var port = FreePort();
        Address = string.Create(CultureInfo.InvariantCulture, $"127.0.0.1:{port},user=server,password={_password}");
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(_password)));
        var users = File.ReadAllText(Path.Combine(Repository.Root, "store", "users.dev.acl"));
        _container = new ContainerBuilder(DevelopmentImages.Of("store"))
            .WithResourceMapping(File.ReadAllBytes(Path.Combine(Repository.Root, "store", "valkey.conf")), FilePath.Of("/etc/valkey/valkey.conf"))
            .WithResourceMapping(Encoding.UTF8.GetBytes(HashOf(users, hash)), FilePath.Of("/run/secrets/store/users.acl"))
            .WithCommand(["valkey-server", "/etc/valkey/valkey.conf", .. options])
            .WithCreateParameterModifier(container => container.HostConfig!.PortBindings = new Dictionary<string, IList<PortBinding>>
            {
                [Port] = [new PortBinding { HostIP = "127.0.0.1", HostPort = port.ToString(CultureInfo.InvariantCulture) }],
            })
            .WithExposedPort(Port)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilCommandIsCompleted("valkey-cli", "-e", "ping"))
            .Build();
    }

    /// <summary>What a server gets in <c>ConnectionStrings:Store</c>.</summary>
    public string Address { get; }

    /// <param name="options">More options for the store, such as a small bound of its memory.</param>
    public static async Task<StoreContainer> StartAsync(params string[] options)
    {
        var store = new StoreContainer(options);
        await store._container.StartAsync(TestContext.Current.CancellationToken);
        return store;
    }

    /// <summary>
    /// A connection of the test itself, which sees every key of the store. The client lets every command through,
    /// so what is refused was refused by the store.
    /// </summary>
    public Task<ConnectionMultiplexer> ConnectAsync() => ConnectionMultiplexer.ConnectAsync(Address + ",allowAdmin=true");

    /// <summary>Ends the store, and with it everything that it holds.</summary>
    public Task StopAsync() => _container.StopAsync(TestContext.Current.CancellationToken);

    /// <summary>Starts a store that stopped, under the same address.</summary>
    public Task StartAgainAsync() => _container.StartAsync(TestContext.Current.CancellationToken);

    /// <summary>The store stands, keeps its connections and answers nothing.</summary>
    public Task HangAsync() => _container.PauseAsync(TestContext.Current.CancellationToken);

    public Task GoOnAsync() => _container.UnpauseAsync(TestContext.Current.CancellationToken);

    /// <summary>What a command inside the container prints.</summary>
    public async Task<string> RunAsync(params string[] command)
    {
        var done = await _container.ExecAsync(command, TestContext.Current.CancellationToken);
        return done.Stdout + done.Stderr;
    }

    /// <summary>Everything that the store wrote to its log.</summary>
    public async Task<string> LogAsync()
    {
        var (output, errors) = await _container.GetLogsAsync(ct: TestContext.Current.CancellationToken);
        return output + errors;
    }

    public ValueTask DisposeAsync() => _container.DisposeAsync();

    private static string HashOf(string users, string hash)
    {
        var start = users.IndexOf('#', StringComparison.Ordinal) + 1;
        return users[..start] + hash + users[(start + hash.Length)..];
    }

    private static int FreePort()
    {
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        return ((IPEndPoint)probe.LocalEndpoint).Port;
    }
}
