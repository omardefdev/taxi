using System.Diagnostics;
using System.Globalization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Persistence.Store;

[assembly: AssemblyFixture(typeof(StoreServer))]

namespace Taxi.IntegrationTests.Support;

/// <summary>
/// One fast store for the whole run. It starts when the first test class asks for it. A test that stops a store,
/// fills it or lets it hang starts a <see cref="StoreContainer"/> of its own.
/// </summary>
public sealed class StoreServer : IAsyncDisposable
{
    private readonly Lazy<Task<StoreContainer>> _container = new(() => StoreContainer.StartAsync());
    private int _classes;

    internal Task<StoreContainer> ContainerAsync() => _container.Value;

    internal string NewPrefix() => string.Create(CultureInfo.InvariantCulture, $"test-{Interlocked.Increment(ref _classes)}");

    public async ValueTask DisposeAsync()
    {
        if (_container.IsValueCreated)
        {
            await (await _container.Value).DisposeAsync();
        }
    }
}

/// <summary>The part of the store that belongs to one test class. The class receives it as a fixture.</summary>
public sealed class TestStore(StoreServer server) : IAsyncLifetime
{
    /// <summary>The first part of every key of this class.</summary>
    public string Prefix { get; } = server.NewPrefix();

    /// <summary>The store with the keys of every class.</summary>
    public StoreContainer Container { get; private set; } = null!;

    public async ValueTask InitializeAsync() => Container = await server.ContainerAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    /// <summary>Names the store in the settings of a server.</summary>
    public void AddTo(IWebHostBuilder builder) => Container.AddTo(builder, Prefix);
}

internal static class StoreSettings
{
    /// <summary>An address that nobody listens at. A store that is away stops no server.</summary>
    public const string Nowhere = "127.0.0.1:1";

    /// <summary>
    /// The environment of a server. <c>Production</c> and <c>Staging</c> want the address of a store, also from a
    /// test that is about something else.
    /// </summary>
    public static void RunIn(this IWebHostBuilder builder, string environment)
    {
        builder.UseEnvironment(environment);
        builder.UseSetting("ConnectionStrings:Store", Nowhere);
        builder.UseSetting(FastStore.PrefixSetting, "nowhere");
    }

    /// <summary>Names this store in the settings of a server.</summary>
    /// <param name="store">The store.</param>
    /// <param name="builder">The server of the test.</param>
    /// <param name="prefix">The first part of the keys of the server.</param>
    /// <param name="patience">
    /// How long the server waits for an answer. Some thirty test classes share one computer, so a store counts as
    /// away later than for a server of people. A test of that limit gives the real one.
    /// </param>
    public static void AddTo(this StoreContainer store, IWebHostBuilder builder, string prefix, TimeSpan? patience = null)
    {
        builder.UseSetting("ConnectionStrings:Store", store.Address);
        builder.UseSetting(FastStore.PrefixSetting, prefix);
        builder.ConfigureServices(services => services.Configure<FastStoreOptions>(
            options => options.Patience = patience ?? TimeSpan.FromSeconds(15)));
    }

    /// <summary>Starts the server when it does not run yet, and waits until it has found its store.</summary>
    internal static async Task UntilItIsThereAsync(TaxiHost host)
    {
        var start = Stopwatch.GetTimestamp();
        while (!host.Services.GetRequiredService<FastStore>().IsThere)
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < TimeSpan.FromSeconds(60), "The server did not find its store within a minute.");
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }
    }
}
