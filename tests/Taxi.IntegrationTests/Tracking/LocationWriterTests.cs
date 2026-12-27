using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Tracking.Application;
using Taxi.Modules.Tracking.Domain;
using Taxi.Shared.Errors;

namespace Taxi.IntegrationTests.Tracking;

/// <summary>The writing in groups, in servers that wait as a real one does, with a moved clock (AC-17-k).</summary>
public sealed class LocationWriterTests(IdentityServer server) : IClassFixture<IdentityServer>
{
    /// <summary>For something that must happen soon.</summary>
    private static readonly TimeSpan Soon = TimeSpan.FromSeconds(20);

    /// <summary>For something that must not happen.</summary>
    private static readonly TimeSpan AWhile = TimeSpan.FromMilliseconds(300);

    private static readonly DateTimeOffset First = new(2027, 3, 1, 12, 0, 0, TimeSpan.Zero);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_points_of_a_second_are_one_write_and_each_answer_comes_after_it()
    {
        var clock = new TestClock { MovesPauses = true };
        await using var host = Start(clock);
        var drivers = new List<AppUser>();
        for (var index = 0; index < 3; index++)
        {
            var driver = await (await server.DriverAsync()).EnterAsync();
            driver.Host = host;
            drivers.Add(driver);
        }

        var answers = drivers.ConvertAll(driver => driver.SendAndCountAsync(Points.Batch(clock.GetUtcNow().AddMinutes(-1), 4)));
        // The first request of a server can take long, and a group begins with its first point.
        await EventHost.WaitUntilAsync(() => WriterOf(host).Waiting == 12);
        await Task.Delay(AWhile, Cancellation);
        Assert.DoesNotContain(answers, answer => answer.IsCompleted);
        Assert.Equal(0, await server.CountPointsAsync(drivers[0]));

        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(["4 0", "4 0", "4 0"], await Task.WhenAll(answers).WaitAsync(Soon, Cancellation));

        // The number of the transaction that wrote each row.
        var accounts = await Task.WhenAll(drivers.Select(server.AccountOfAsync));
        Assert.Single(await server.QueryAsync<string>(
            $"SELECT DISTINCT xmin::text FROM tracking.location_pings WHERE driver_id IN ({string.Join(", ", accounts.Select(id => $"'{id}'"))})"));
    }

    [Fact]
    public async Task A_group_waits_as_long_as_the_setting_says_and_the_next_one_begins_with_its_first_point()
    {
        var clock = new TestClock { MovesPauses = true };
        await using var host = Start(clock);
        var writer = WriterOf(host);
        await host.SetAsync("cfg.tracking.write_batch_s", "3");

        var one = writer.WriteAsync(Pings(Guid.CreateVersion7(), 2));
        clock.Advance(TimeSpan.FromSeconds(2));
        var other = writer.WriteAsync(Pings(Guid.CreateVersion7(), 3));
        await Task.Delay(AWhile, Cancellation);
        Assert.False(one.IsCompleted || other.IsCompleted);

        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal((2, 3), ((await one.WaitAsync(Soon, Cancellation)).Count, (await other.WaitAsync(Soon, Cancellation)).Count));

        var next = writer.WriteAsync(Pings(Guid.CreateVersion7(), 1));
        clock.Advance(TimeSpan.FromSeconds(2));
        await Task.Delay(AWhile, Cancellation);
        Assert.False(next.IsCompleted);
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Single(await next.WaitAsync(Soon, Cancellation));

        await host.SetAsync("cfg.tracking.write_batch_s", "1");
    }

    [Fact]
    public async Task A_full_group_is_written_at_once()
    {
        await using var host = Start(new TestClock { MovesPauses = true });
        var writer = WriterOf(host);

        // One point fewer than a full group, and then the last batch goes into the next one.
        var full = Enumerable.Range(0, 9).Select(_ => writer.WriteAsync(Pings(Guid.CreateVersion7(), 500)))
            .Append(writer.WriteAsync(Pings(Guid.CreateVersion7(), 499))).ToList();
        await Task.Delay(AWhile, Cancellation);
        Assert.DoesNotContain(full, write => write.IsCompleted);
        var next = writer.WriteAsync(Pings(Guid.CreateVersion7(), 2));
        Assert.Equal(4_999, (await Task.WhenAll(full).WaitAsync(Soon, Cancellation)).Sum(added => added.Count));
        Assert.False(next.IsCompleted);

        // The rest of the next one.
        var rest = Enumerable.Range(0, 9).Select(_ => writer.WriteAsync(Pings(Guid.CreateVersion7(), 500)))
            .Append(writer.WriteAsync(Pings(Guid.CreateVersion7(), 498))).Append(next);
        Assert.Equal(5_000, (await Task.WhenAll(rest).WaitAsync(Soon, Cancellation)).Sum(added => added.Count));
    }

    [Fact]
    public async Task A_write_that_fails_answers_everybody_and_the_next_group_is_written()
    {
        var clock = new TestClock { MovesPauses = true };
        var log = new CapturedLog();
        await using var host = Start(clock, log);
        var writer = WriterOf(host);
        var driver = await (await server.DriverAsync()).EnterAsync();
        driver.Host = host;
        var (one, other) = (Pings(Guid.CreateVersion7(), 2), Pings(Guid.CreateVersion7(), 3));

        await server.QueryAsync<int>("ALTER TABLE tracking.location_pings RENAME TO gone; SELECT 1");
        var batch = Points.Batch(clock.GetUtcNow().AddMinutes(-1), 4);
        try
        {
            var failures = new[] { writer.WriteAsync(one), writer.WriteAsync(other) };
            clock.Advance(TimeSpan.FromSeconds(1));
            Assert.All(failures, failure => Assert.Equal(
                CommonErrors.TemporarilyUnavailable,
                Assert.ThrowsAsync<AppException>(() => failure.WaitAsync(Soon, Cancellation)).GetAwaiter().GetResult().Error));

            var answer = driver.SendAsync(batch);
            await MoveUntilAsync(clock, answer);
            Assert.Equal("503 common.temporarily_unavailable", AppUser.Short(await answer));
        }
        finally
        {
            await server.QueryAsync<int>("ALTER TABLE tracking.gone RENAME TO location_pings; SELECT 1");
        }

        Assert.Equal(0, await server.CountPointsAsync(driver));
        var again = driver.SendAndCountAsync(batch);
        await MoveUntilAsync(clock, again);
        Assert.Equal("4 0", await again);

        // The log names how many points, and none of them.
        Assert.Contains(log.Lines, line => line.Contains("5 points could not be written", StringComparison.Ordinal));
        Assert.DoesNotContain(log.Lines, line => line.Contains("33.5", StringComparison.Ordinal) || line.Contains("36.3", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_full_queue_says_no_at_once()
    {
        await using var host = Start(new TestClock { MovesPauses = true });
        var writer = WriterOf(host);
        List<Task<IReadOnlyList<LocationPing>>> waiting;
        await using (var connection = new NpgsqlConnection(server.Connection))
        {
            await connection.OpenAsync(Cancellation);
            await using var transaction = await connection.BeginTransactionAsync(Cancellation);
            await using (var command = new NpgsqlCommand("LOCK TABLE tracking.location_pings IN ACCESS EXCLUSIVE MODE", connection, transaction))
            {
                await command.ExecuteNonQueryAsync(Cancellation);
            }

            waiting = [.. Enumerable.Range(0, 100).Select(_ => writer.WriteAsync(Pings(Guid.CreateVersion7(), 500)))];
            var refused = writer.WriteAsync(Pings(Guid.CreateVersion7(), 1));
            Assert.True(refused.IsFaulted);
            Assert.Equal(CommonErrors.TemporarilyUnavailable, (await Assert.ThrowsAsync<AppException>(() => refused)).Error);
            Assert.DoesNotContain(waiting, write => write.IsCompleted);
        }

        Assert.Equal(LocationWriter.MostWaiting, (await Task.WhenAll(waiting).WaitAsync(Soon, Cancellation)).Sum(added => added.Count));
        var next = writer.WriteAsync(Pings(Guid.CreateVersion7(), 500));
        Assert.False(next.IsFaulted);
    }

    [Fact]
    public async Task A_server_that_stops_writes_what_waits()
    {
        await using var one = Start(new TestClock { MovesPauses = true });
        await using var other = Start(new TestClock { MovesPauses = true });
        var driver = Guid.CreateVersion7();
        var (first, last) = (WriterOf(one).WriteAsync(Pings(Guid.CreateVersion7(), 7)), WriterOf(other).WriteAsync(Pings(driver, 5)));
        await Task.Delay(AWhile, Cancellation);
        Assert.False(first.IsCompleted || last.IsCompleted);

        // A server that begins to stop first answers what it began, so nobody waits for others any more.
        one.Services.GetRequiredService<IHostApplicationLifetime>().StopApplication();
        Assert.Equal(7, (await first.WaitAsync(Soon, Cancellation)).Count);

        // The writer ends after its last group, and takes nothing after that.
        await WriterOf(other).StopAsync(Cancellation);
        Assert.Equal(5, Assert.Single(await server.QueryAsync<long>($"SELECT count(*) FROM tracking.location_pings WHERE driver_id = '{driver}'")));
        Assert.Equal(5, (await last.WaitAsync(Soon, Cancellation)).Count);
        await Assert.ThrowsAsync<AppException>(() => WriterOf(other).WriteAsync(Pings(Guid.CreateVersion7(), 1)));
    }

    [Fact]
    public async Task Two_servers_store_the_same_points_once()
    {
        await using var one = Start(new TestClock());
        await using var other = Start(new TestClock());
        var drivers = Enumerable.Range(0, 20).Select(_ => Guid.CreateVersion7()).ToList();

        // Each batch comes twice to one server too, and to the other one in another order.
        var writes = drivers.Concat(drivers).Select(driver => WriterOf(one).WriteAsync(Pings(driver, 50)))
            .Concat(drivers.AsEnumerable().Reverse().Select(driver => WriterOf(other).WriteAsync([.. Pings(driver, 50).Reverse()])));
        var added = await Task.WhenAll(writes).WaitAsync(Soon, Cancellation);

        Assert.Equal(1_000, added.Sum(points => points.Count));
        Assert.Equal(1_000, Assert.Single(await server.QueryAsync<long>(
            $"SELECT count(*) FROM tracking.location_pings WHERE driver_id IN ({string.Join(", ", drivers.Select(driver => $"'{driver}'"))})")));
    }

    /// <summary>A server with a clock of its own, whose groups wait.</summary>
    private TaxiHost Start(TestClock clock, CapturedLog? log = null) => server.Start(builder =>
    {
        log?.AddTo(builder);
        builder.ConfigureServices(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.Configure<LocationWriterOptions>(writer => writer.Waits = true);
        });
    });

    private static LocationWriter WriterOf(TaxiHost host) => host.Services.GetRequiredService<LocationWriter>();

    /// <summary>Moves the clock until the answer is there. The request may come after the first step.</summary>
    private static async Task MoveUntilAsync(TestClock clock, Task answer)
    {
        for (var turn = 0; turn < 200 && !answer.IsCompleted; turn++)
        {
            clock.Advance(TimeSpan.FromSeconds(1));
            await Task.WhenAny(answer, Task.Delay(100, Cancellation));
        }

        Assert.True(answer.IsCompleted);
    }

    private static IReadOnlyList<LocationPing> Pings(Guid driver, int count) => [.. Enumerable.Range(0, count).Select(index => new LocationPing
    {
        DriverId = driver,
        MeasuredAt = First.AddSeconds(index),
        Place = new(33.5 + (index * 0.0001), 36.3),
        AccuracyMetres = 6,
        IsMock = false,
        SentAt = First.AddSeconds(count),
        ReceivedAt = First.AddSeconds(count),
        CountsAt = First.AddSeconds(index),
    })];
}
