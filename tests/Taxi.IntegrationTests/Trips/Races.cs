using Npgsql;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.Trips;

/// <summary>
/// Races of two sides. A lock that both need holds them until both have read what they decide on and wait for each other,
/// so that they meet every time and not only on a slow computer. Each side comes first in every second race.
/// </summary>
internal static class Races
{
    /// <summary>So many races of each pair.</summary>
    public const int Count = 100;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    /// <summary>What holds some trips, for <see cref="MeetAsync"/>.</summary>
    public static string HoldOf(params Guid[] trips) =>
        $"SELECT 1 FROM trips.trips WHERE id IN ({string.Join(", ", trips.Select(id => $"'{id}'"))}) FOR UPDATE";

    /// <summary>Lets two sides meet at a lock that the test holds, until both of them wait.</summary>
    /// <param name="server">The server whose database both use.</param>
    /// <param name="number">The number of the race. It says who comes first.</param>
    /// <param name="hold">Takes the lock.</param>
    /// <param name="first">One side.</param>
    /// <param name="second">The other side.</param>
    public static async Task<(TFirst First, TSecond Second)> MeetAsync<TFirst, TSecond>(
        IdentityServer server, int number, string hold, Func<Task<TFirst>> first, Func<Task<TSecond>> second)
    {
        await using var connection = await DatabasePools.Of(server.Connection).OpenConnectionAsync(Cancellation);
        await using var holder = await connection.BeginTransactionAsync(Cancellation);
        await RunAsync(hold);
        Task<TFirst>? one = null;
        Task<TSecond>? two = null;
        for (var waiting = 1; waiting <= 2; waiting++)
        {
            if (waiting == 1 == (number % 2 == 0))
            {
                one = first();
            }
            else
            {
                two = second();
            }

            await RunAsync(Until(waiting));
        }

        await holder.RollbackAsync(Cancellation);
        return (await one!, await two!);

        async Task RunAsync(string sql)
        {
            await using var command = new NpgsqlCommand(sql, connection, holder);
            await command.ExecuteNonQueryAsync(Cancellation);
        }
    }

    /// <summary>
    /// Waits inside the database until so many of its connections wait for a lock. A race waits
    /// twice, and the pauses of a test would take longer than the races.
    /// </summary>
    public static string Until(int waiting) =>
        $"""
        DO $$
        BEGIN
            FOR turn IN 1..5000 LOOP
                PERFORM pg_stat_clear_snapshot();
                IF (SELECT count(*) FROM pg_stat_activity WHERE datname = current_database() AND wait_event_type = 'Lock') >= {waiting} THEN
                    RETURN;
                END IF;
                PERFORM pg_sleep(0.002);
            END LOOP;
            RAISE EXCEPTION 'The two sides did not meet.';
        END $$
        """;
}
