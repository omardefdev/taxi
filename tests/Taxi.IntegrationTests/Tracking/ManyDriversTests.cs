using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Tracking.Application;
using Taxi.Shared.Tracking;

namespace Taxi.IntegrationTests.Tracking;

/// <summary>
/// AC-17-l: 300 drivers in one server whose writer waits as a real one does (N-04). It shows what the writer does with
/// them, and not how long the whole way takes under this load.
/// </summary>
public sealed class ManyDriversTests(IdentityServer server, TestStore store, ITestOutputHelper output)
    : IClassFixture<IdentityServer>, IClassFixture<TestStore>
{
    private const int Drivers = 300;
    private const int Rounds = 10;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Every_point_is_stored_once_and_the_writes_are_few()
    {
        var clock = new TestClock();
        await using var host = server.Start(builder =>
        {
            store.AddTo(builder);
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<TimeProvider>(clock);
                services.Configure<LocationWriterOptions>(writer => writer.Waits = true);
            });
        });
        await StoreSettings.UntilItIsThereAsync(host);
        var writer = host.Services.GetRequiredService<LocationWriter>();
        var drivers = new List<AppUser>();
        foreach (var some in Enumerable.Range(0, Drivers).Chunk(30))
        {
            drivers.AddRange(await Task.WhenAll(some.Select(async _ =>
            {
                var driver = await (await server.DriverAsync()).EnterAsync();
                driver.Host = host;
                return driver;
            })));
        }

        // The server has found its store in real time. The groups of the writer wait for this test from now on.
        clock.MovesPauses = true;
        var (asked, added, known) = (0, 0, 0);
        var time = Stopwatch.StartNew();
        for (var round = 0; round < Rounds; round++)
        {
            clock.Advance(TimeSpan.FromSeconds(10));
            // One driver in ten sends its batch twice, as after an answer that got lost.
            var answers = drivers.SelectMany((driver, index) =>
            {
                var batch = Points.Batch(clock.GetUtcNow().AddSeconds(-2), 1);
                return Enumerable.Range(0, index % 10 == 0 ? 2 : 1).Select(_ => driver.SendAndCountAsync(batch));
            }).ToList();
            await EventHost.WaitUntilAsync(() => writer.Waiting == answers.Count);
            Assert.DoesNotContain(answers, answer => answer.IsCompleted);

            clock.Advance(TimeSpan.FromSeconds(1));

            foreach (var answer in await Task.WhenAll(answers).WaitAsync(TimeSpan.FromSeconds(30), Cancellation))
            {
                var parts = answer.Split(' ');
                (asked, added, known) = (asked + 1, added + int.Parse(parts[0], null), known + int.Parse(parts[1], null));
            }
        }

        var accounts = await server.QueryAsync<Guid>("SELECT DISTINCT driver_id FROM tracking.location_pings");
        var stored = Assert.Single(await server.QueryAsync<long>("SELECT count(*) FROM tracking.location_pings"));
        var writes = Assert.Single(await server.QueryAsync<long>("SELECT count(DISTINCT xmin::text) FROM tracking.location_pings"));
        output.WriteLine($"{asked} requests, {added} new points, {known} known ones, {stored} rows, {writes} writes, {time.ElapsedMilliseconds} ms");

        Assert.Equal((Drivers * Rounds * 11 / 10, Drivers * Rounds, Drivers * Rounds / 10), (asked, added, known));
        Assert.Equal((Drivers, (long)added), (accounts.Count, stored));
        Assert.InRange(writes, Rounds, Rounds * 2);

        // The store has the newest place of each of them.
        await using var scope = host.Services.CreateAsyncScope();
        var located = await scope.ServiceProvider.GetRequiredService<IDriverLocator>().ListAsync(TimeSpan.FromSeconds(5), Cancellation);
        Assert.Equal(accounts.Order(), located!.Select(driver => driver.DriverId).Order());
        Assert.Single(located!.Select(driver => driver.At).Distinct());
    }
}
