using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Persistence.Store;

namespace Taxi.IntegrationTests.Store;

/// <summary>AC-17-d: the one place that asks the fast store, and what a server without one does.</summary>
public sealed class FastStoreTests(TestDatabase database, TestStore store, StoreServer server)
    : IClassFixture<TestDatabase>, IClassFixture<TestStore>
{
    [Fact]
    public async Task A_number_with_a_fraction_comes_back_as_it_was()
    {
        await using var host = new TaxiHost(database.Connection, store.AddTo);
        var fast = host.Services.GetRequiredService<FastStore>();

        var added = await fast.AskAsync(async keys =>
        {
            await keys.HashSetAsync("numbers", [new("place", 36.2021), new("small", -0.000001), new("whole", 1000000)]);
            return await keys.HashGetAsync("numbers", ["place", "small", "whole"]);
        });

        Assert.Equal([36.2021, -0.000001, 1000000], added!.Select(value => (double)value));
        await using var own = await store.Container.ConnectAsync();
        // As the store holds it, for a server with another culture.
        Assert.StartsWith("36.2021", (string?)await own.GetDatabase().HashGetAsync($"{store.Prefix}:numbers", "place"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Two_test_classes_do_not_see_the_keys_of_each_other()
    {
        var other = new TestStore(server);
        await other.InitializeAsync();
        await using var first = new TaxiHost(database.Connection, store.AddTo);
        await using var second = new TaxiHost(database.Connection, other.AddTo);

        await WriteAsync(first, "same", "first");
        await WriteAsync(second, "same", "second");

        Assert.NotEqual(store.Prefix, other.Prefix);
        Assert.Equal("first", await ReadAsync(first, "same"));
        Assert.Equal("second", await ReadAsync(second, "same"));
    }

    [Fact]
    public async Task The_store_keeps_nothing_on_a_disk_and_writes_down_nothing_that_it_gets()
    {
        await using var own = await StoreContainer.StartAsync();
        await using var connection = await own.ConnectAsync();

        await connection.GetDatabase().StringSetAsync("place", "36.2021,37.1343");
        await Assert.ThrowsAsync<RedisServerException>(() => connection.GetDatabase().ExecuteAsync("CONFIG", "GET", "*"));
        await Assert.ThrowsAsync<RedisServerException>(() => connection.GetDatabase().ExecuteAsync("KEYS", "*"));
        await Assert.ThrowsAsync<RedisServerException>(() => connection.GetDatabase().ExecuteAsync("FLUSHALL"));

        // Whoever names no user may ask for a sign of life, and for nothing else.
        Assert.Equal("PONG", (await own.RunAsync("valkey-cli", "-e", "ping")).Trim());
        Assert.StartsWith("NOPERM", await own.RunAsync("valkey-cli", "-e", "get", "place"), StringComparison.Ordinal);
        await own.StopAsync();
        var log = await own.LogAsync();
        Assert.Contains("bye bye", log, StringComparison.Ordinal);
        Assert.DoesNotContain("36.2021", log, StringComparison.Ordinal);
        Assert.DoesNotContain("password", log, StringComparison.OrdinalIgnoreCase);
        await own.StartAgainAsync();
        Assert.Equal("", (await own.RunAsync("ls", "-A", "/data")).Trim());
    }

    [Fact]
    public async Task A_store_that_is_full_refuses_a_write_and_counts_as_away_until_it_has_room()
    {
        await using var own = await StoreContainer.StartAsync("--maxmemory", "2mb");
        var log = new CapturedLog();
        await using var host = new TaxiHost(database.Connection, builder =>
        {
            own.AddTo(builder, "full");
            log.AddTo(builder);
        });
        using var client = host.CreateClient();
        await using var connection = await own.ConnectAsync();
        // What a connection needs counts too, so a little room can come back while the test looks. The next filling
        // goes on where the last one ended: a small value in the place of a large one would make room itself.
        var filled = 0;
        await UntilAsync(async () =>
        {
            (filled, var refused) = await FillAsync(connection.GetDatabase(), filled);
            Assert.StartsWith("OOM", refused, StringComparison.Ordinal);
            return await WriteAsync(host, "more", "1") is null
                && !host.Services.GetRequiredService<FastStore>().IsThere
                && await ReadyAsync(client) == HttpStatusCode.ServiceUnavailable;
        });
        // Nothing was dropped to make room.
        Assert.True(await connection.GetDatabase().KeyExistsAsync("fill-0"));
        Assert.Contains(log.Lines, line => line.Contains("The fast store is away (OOM)", StringComparison.Ordinal));

        await connection.GetDatabase().KeyDeleteAsync([.. Enumerable.Range(0, 20).Select(number => (RedisKey)$"fill-{number}")]);

        Assert.Equal(HttpStatusCode.OK, await ReadyAsync(client));
        Assert.NotNull(await WriteAsync(host, "more", "1"));
    }

    [Fact]
    public async Task A_store_that_stops_costs_one_warning_and_one_line_and_the_readiness_follows_it()
    {
        await using var own = await StoreContainer.StartAsync();
        var log = new CapturedLog();
        await using var host = new TaxiHost(database.Connection, builder =>
        {
            own.AddTo(builder, "stops");
            log.AddTo(builder);
        });
        using var client = host.CreateClient();
        Assert.Equal(HttpStatusCode.OK, await ReadyAsync(client));

        await own.StopAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, await ReadyAsync(client));
        for (var question = 0; question < 20; question++)
        {
            Assert.Null(await ReadAsync(host, "anything"));
        }

        // The process itself runs, and the proxy asks no more than that.
        using var health = await client.GetAsync(new Uri("/health", UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);

        await own.StartAgainAsync();
        await UntilAsync(() => host.Services.GetRequiredService<FastStore>().IsThere);

        Assert.Equal(HttpStatusCode.OK, await ReadyAsync(client));
        Assert.Equal(["Warning", "Information"], LinesOfTheStore(log));
    }

    [Fact]
    public async Task A_store_that_hangs_costs_one_wait_of_two_seconds_and_no_second_one()
    {
        await using var own = await StoreContainer.StartAsync();
        await using var host = new TaxiHost(database.Connection, builder =>
        {
            own.AddTo(builder, "hangs", TimeSpan.FromSeconds(2));
            // Only the question of this test finds out.
            builder.ConfigureServices(services => services.Configure<FastStoreOptions>(options => options.Pause = TimeSpan.FromMinutes(5)));
        });
        Assert.NotNull(await WriteAsync(host, "key", "value"));

        await own.HangAsync();
        var first = TimeProvider.System.GetTimestamp();
        Assert.Null(await ReadAsync(host, "key"));
        var second = TimeProvider.System.GetTimestamp();
        Assert.Null(await ReadAsync(host, "key"));
        var end = TimeProvider.System.GetTimestamp();
        await own.GoOnAsync();

        Assert.InRange(TimeProvider.System.GetElapsedTime(first, second), TimeSpan.FromSeconds(1.9), TimeSpan.FromSeconds(4));
        Assert.InRange(TimeProvider.System.GetElapsedTime(second, end), TimeSpan.Zero, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task A_server_starts_without_its_store_and_finds_it_later()
    {
        await using var own = await StoreContainer.StartAsync();
        await own.StopAsync();
        var log = new CapturedLog();
        await using var host = new TaxiHost(database.Connection, builder =>
        {
            own.AddTo(builder, "late", TimeSpan.FromSeconds(2));
            log.AddTo(builder);
        });
        using var client = host.CreateClient();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, await ReadyAsync(client));
        Assert.Null(await WriteAsync(host, "key", "value"));

        await own.StartAgainAsync();
        await UntilAsync(() => host.Services.GetRequiredService<FastStore>().IsThere);

        Assert.NotNull(await WriteAsync(host, "key", "value"));
        Assert.Equal(["Warning", "Information"], LinesOfTheStore(log));
    }

    [Fact]
    public async Task A_server_that_names_no_store_is_ready_and_gets_nothing_from_it()
    {
        await using var host = new TaxiHost(database.Connection);
        using var client = host.CreateClient();

        Assert.Equal(HttpStatusCode.OK, await ReadyAsync(client));
        Assert.Null(await WriteAsync(host, "key", "value"));
    }

    [Fact]
    public async Task A_command_opens_no_connection_to_the_store()
    {
        await database.MigrateOnceAsync();
        using var nobody = new TcpListener(IPAddress.Loopback, 0);
        nobody.Start();

        var (exitCode, _, errors) = await HostProcess.RunAsync(
            "add-driver", IdentityServer.NewPhone(), "سامر", "--environment", "Staging", "--ConnectionStrings:Taxi=" + database.Connection,
            $"--ConnectionStrings:Store={nobody.LocalEndpoint},password=none", "--Store:Prefix=command");

        Assert.Equal((0, ""), (exitCode, errors));
        Assert.False(nobody.Pending());
    }

    /// <summary>The text that the store kept, or nothing when it is away.</summary>
    private static async Task<string?> WriteAsync(TaxiHost host, string key, string text)
    {
        var written = await host.Services.GetRequiredService<FastStore>().AskAsync(async keys =>
        {
            await keys.StringSetAsync(key, text);
            return new RedisValue[] { text };
        });
        return written is null ? null : (string?)written[0];
    }

    private static async Task<string?> ReadAsync(TaxiHost host, string key)
    {
        var read = await host.Services.GetRequiredService<FastStore>().AskAsync(keys => keys.StringGetAsync([key]));
        return read is null ? null : (string?)read[0];
    }

    /// <summary>Writes values until the store takes none. The first one gets this number.</summary>
    /// <returns>The number after the last one, and the words with which the store refused.</returns>
    private static async Task<(int Next, string Refused)> FillAsync(IDatabase keys, int number)
    {
        var refused = "";
        // A value counts already while it comes in, so a smaller one still fits where a large one did not.
        foreach (var size in (int[])[50_000, 5_000, 500, 1])
        {
            for (var isFull = false; !isFull; number++)
            {
                // A store of two megabytes that takes so much drops something to make room.
                Assert.True(number < 10_000, "The store is never full.");
                try
                {
                    await keys.StringSetAsync($"fill-{number}", new string('x', size));
                }
                catch (RedisServerException full)
                {
                    (isFull, refused) = (true, full.Message);
                }
            }
        }

        return (number, refused);
    }

    private static async Task<HttpStatusCode> ReadyAsync(HttpClient client)
    {
        using var response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative), TestContext.Current.CancellationToken);
        return response.StatusCode;
    }

    private static Task UntilAsync(Func<bool> isSo) => UntilAsync(() => Task.FromResult(isSo()));

    /// <summary>It has an end, so that a broken rule makes a test fail and does not keep the run.</summary>
    private static async Task UntilAsync(Func<Task<bool>> isSo)
    {
        var start = Stopwatch.GetTimestamp();
        while (!await isSo())
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < TimeSpan.FromSeconds(60), "It did not happen within a minute.");
            await Task.Delay(50, TestContext.Current.CancellationToken);
        }
    }

    private static IEnumerable<string?> LinesOfTheStore(CapturedLog log) => log.Entries
        .Where(entry => entry.GetRawText().Contains("The fast store", StringComparison.Ordinal))
        .Select(entry => entry.GetProperty("level").GetString());
}
