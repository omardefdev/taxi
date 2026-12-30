using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Tracking.Application;
using Taxi.Modules.Tracking.Domain;
using Taxi.Shared.Primitives;

namespace Taxi.IntegrationTests.Tracking;

/// <summary>
/// A server for the tables of the points. Its clock stands in the year 2031. The migration makes the partitions of the real
/// months, so no test with this clock changes its result with the day on which it runs.
/// </summary>
internal sealed class PointHost(TestDatabase database, TaxiHost host, TestClock clock) : IAsyncDisposable
{
    /// <summary>Its first moment, in the middle of a month.</summary>
    public static readonly DateTimeOffset Start = new(2031, 5, 20, 9, 30, 0, TimeSpan.Zero);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public TaxiHost Host => host;

    public TestClock Clock => clock;

    public TestDatabase Database => database;

    public DateTimeOffset Now => clock.GetUtcNow();

    public static async Task<PointHost> StartAsync(TestDatabase database, Action<IWebHostBuilder>? configure = null)
    {
        await database.MigrateOnceAsync();
        var clock = new TestClock();
        clock.Advance(Start - clock.GetUtcNow());
        return new(database, new(database.Connection, builder =>
        {
            builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(clock));
            configure?.Invoke(builder);
        }), clock);
    }

    /// <summary>One point as the server would store it, measured by a clock that is right.</summary>
    public static LocationPing Ping(
        Guid driver, DateTimeOffset measuredAt, GeoPoint? place = null, PointVerdict verdict = PointVerdict.Accepted,
        bool isMock = false, DateTimeOffset? countsAt = null, DateTimeOffset? receivedAt = null, int accuracy = 6) => new()
        {
            DriverId = driver,
            MeasuredAt = measuredAt,
            Place = place ?? new(33.5, 36.3),
            AccuracyMetres = accuracy,
            SpeedMetresPerSecond = 11.25,
            DirectionDegrees = 87.5,
            IsMock = isMock,
            SentAt = measuredAt,
            ReceivedAt = receivedAt ?? measuredAt,
            CountsAt = countsAt ?? measuredAt,
            Verdict = verdict,
        };

    /// <returns>How many of the points were new.</returns>
    public Task<int> AddAsync(params IReadOnlyCollection<LocationPing> pings) =>
        CallAsync<ILocationStore, int>(async store => (await store.AddAsync(pings, Cancellation)).Count);

    /// <summary>The app of a driver sends points, through the checks and the writer.</summary>
    public Task<LocationsReceived> ReceiveAsync(Guid driver, DateTimeOffset sentAt, params MeasuredPoint[] points) =>
        host.Services.GetRequiredService<ILocationIngest>().ReceiveAsync(driver, sentAt, points);

    public Task<int> MakeMonthsAsync() => CallAsync<MonthsAhead, int>(round => round.RunAsync(Cancellation));

    /// <summary>The partitions of the year of this clock and of the one after it, and the one for everything else.</summary>
    public Task<List<string>> PartitionsAsync() => database.QueryAsync<string>(
        """
        SELECT inhrelid::regclass::text FROM pg_inherits
        WHERE inhparent = 'tracking.location_pings'::regclass AND inhrelid::regclass::text ~ '_(2031|2032)_|_elsewhere$' ORDER BY 1
        """);

    /// <summary>Each point of a driver as <c>measured time, partition</c>, in the order of the times.</summary>
    public Task<List<string>> PointsAsync(Guid driver) => database.QueryAsync<string>(
        $"""
        SELECT to_char(measured_at AT TIME ZONE 'UTC', 'YYYY-MM-DD HH24:MI:SS ') || replace(tableoid::regclass::text, 'tracking.location_pings_', '')
        FROM tracking.location_pings WHERE driver_id = '{driver}' ORDER BY measured_at
        """);

    public async Task<TAnswer> CallAsync<TService, TAnswer>(Func<TService, Task<TAnswer>> call)
        where TService : notnull
    {
        await using var scope = host.Services.CreateAsyncScope();
        return await call(scope.ServiceProvider.GetRequiredService<TService>());
    }

    public ValueTask DisposeAsync() => host.DisposeAsync();
}
