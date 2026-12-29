using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Trips.Application;
using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Trips;

/// <summary>What the database itself keeps, refuses and guards (AC-16-s, and the guards of PLAN-16 sections 3.5 and 3.8).</summary>
public sealed class TripTableTests(TestDatabase database) : IClassFixture<TestDatabase>, IAsyncLifetime
{
    private readonly TestClock _clock = new();
    private TaxiHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await database.MigrateOnceAsync();
        _host = new(database.Connection, builder => builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(_clock)));
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task The_database_refuses_the_deletion_of_a_trip_and_every_change_of_its_events()
    {
        await TripRows.SearchAsync(_host, _clock.GetUtcNow());
        Assert.Equal([PostgresServer.ApplicationRole], await database.QueryAsync<string>("SELECT current_user::text"));

        await AssertRefusedAsync();
        // The application owns the tables, so it could take the rights back. The triggers still refuse.
        await database.ExecuteAsync("GRANT DELETE, TRUNCATE ON trips.trips TO CURRENT_USER; GRANT UPDATE, DELETE, TRUNCATE ON trips.trip_events TO CURRENT_USER");
        await AssertRefusedAsync();

        async Task AssertRefusedAsync()
        {
            foreach (var sql in (string[])
                [
                    "DELETE FROM trips.trips", "TRUNCATE trips.trips CASCADE",
                    "UPDATE trips.trip_events SET to_state = 'Completed'", "DELETE FROM trips.trip_events", "TRUNCATE trips.trip_events",
                ])
            {
                var refusal = await Assert.ThrowsAsync<PostgresException>(() => database.ExecuteAsync(sql));
                Assert.Equal((sql, PostgresErrorCodes.InsufficientPrivilege), (sql, refusal.SqlState));
            }
        }
    }

    [Fact]
    public async Task The_database_refuses_every_change_of_a_trip_that_has_ended()
    {
        var ended = new List<Guid>();
        foreach (var state in (TripState[])[TripState.Completed, TripState.Cancelled, TripState.NoDriverFound])
        {
            ended.Add(await EndedAsync(state));
        }

        var open = await TripRows.SearchAsync(_host, _clock.GetUtcNow());
        foreach (var id in ended)
        {
            foreach (var change in (string[])["row_version = row_version", "final_fare = 1", "invoice_number = 99", "state = 'Searching'", "driver_first_name = NULL"])
            {
                var refusal = await Assert.ThrowsAsync<PostgresException>(() => database.ExecuteAsync($"UPDATE trips.trips SET {change} WHERE id = '{id}'"));
                Assert.Equal((change, PostgresErrorCodes.InsufficientPrivilege), (change, refusal.SqlState));
            }
        }

        // The rule is for each row: a trip that goes on still changes, also beside one that has ended.
        await database.ExecuteAsync($"UPDATE trips.trips SET arrival_radius_metres = 200 WHERE id = '{open}'");
        await Assert.ThrowsAsync<PostgresException>(() => database.ExecuteAsync("UPDATE trips.trips SET arrival_radius_metres = 300"));
        Assert.Equal([200], await database.QueryAsync<int>($"SELECT arrival_radius_metres FROM trips.trips WHERE id = '{open}'"));
    }

    [Fact]
    public async Task The_database_gives_a_completed_trip_its_number_and_refuses_a_second_one()
    {
        var (first, second) = (await EndedAsync(TripState.Completed), await EndedAsync(TripState.Completed));
        Assert.Equal((await TripRows.ReadAsync(_host, first)).InvoiceNumber + 1, (await TripRows.ReadAsync(_host, second)).InvoiceNumber);

        var open = await TripRows.SearchAsync(_host, _clock.GetUtcNow());
        // No other trip has one, whoever writes it.
        await AssertSqlAsync(PostgresErrorCodes.CheckViolation, $"UPDATE trips.trips SET invoice_number = 1000 WHERE id = '{open}'");
        // The index stands behind the turn of the numbers.
        await database.ExecuteAsync(Copy(first));
        await AssertSqlAsync(PostgresErrorCodes.UniqueViolation, Copy(first));
    }

    [Fact]
    public async Task The_database_takes_one_code_that_counts_and_one_rating_of_a_party_with_one_to_five_stars()
    {
        var id = await TripRows.SearchAsync(_host, _clock.GetUtcNow());
        await TripRows.TakeAsync(_host, id, TripRows.Accept(Guid.NewGuid(), _clock.GetUtcNow()));
        const string Code = "INSERT INTO trips.trip_codes (id, trip_id, sealed, attempts_left, made_at, ended_at, sms) VALUES (gen_random_uuid(), '{0}', 'x', 5, now(), {1}, 'Waiting')";
        await AssertSqlAsync(PostgresErrorCodes.UniqueViolation, Sql(Code, id, "NULL"));
        await database.ExecuteAsync(Sql(Code, id, "now()"));

        const string Rating = "INSERT INTO trips.ratings (id, trip_id, rater_kind, rater_id, driver_id, stars, created_at) VALUES (gen_random_uuid(), '{0}', '{1}', gen_random_uuid(), gen_random_uuid(), {2}, now())";
        await AssertSqlAsync(PostgresErrorCodes.CheckViolation, Sql(Rating, id, "Rider", 0));
        await AssertSqlAsync(PostgresErrorCodes.CheckViolation, Sql(Rating, id, "Rider", 6));
        await database.ExecuteAsync(Sql(Rating, id, "Rider", 5));
        await AssertSqlAsync(PostgresErrorCodes.UniqueViolation, Sql(Rating, id, "Rider", 1));
        // The driver is another party, from F-28 on.
        await database.ExecuteAsync(Sql(Rating, id, "Driver", 1));

        static string Sql(string text, params object[] values) => string.Format(System.Globalization.CultureInfo.InvariantCulture, text, values);
    }

    [Fact]
    public async Task A_trip_comes_back_from_the_database_as_it_was()
    {
        var id = await TripRows.SearchAsync(_host, _clock.GetUtcNow());
        var driver = Guid.NewGuid();
        await TripRows.TakeAsync(_host, id, TripRows.Accept(driver, _clock.GetUtcNow()));
        _clock.Advance(TimeSpan.FromMinutes(3));

        var cancelled = await TripRows.TakeAsync(_host, id, new CancelAct
        {
            Actor = TripActor.Staff(Guid.NewGuid()),
            At = _clock.GetUtcNow(),
            Reason = CancellationReason.AdminOther,
            Text = "سبب",
        });

        var read = await TripRows.ReadAsync(_host, id);
        Assert.All(
            typeof(Trip).GetProperties(BindingFlags.Instance | BindingFlags.Public),
            property => Assert.Equal((property.Name, property.GetValue(cancelled)), (property.Name, property.GetValue(read))));
        Assert.Equal((TripState.Cancelled, 4, driver), (read.State, read.RowVersion, read.DriverId));
        Assert.True(read.Number > 0);
        // The names of the glossary, and the code of the lifecycle file.
        Assert.Equal(
            ["- - Requested 1 Rider", "StartSearch Requested Searching 2 Rider", "Accept Searching Accepted 3 Driver", "Cancel Accepted Cancelled 4 Staff admin_other سبب"],
            await database.QueryAsync<string>(
                $"""
                SELECT concat_ws(' ', coalesce(step, '-'), coalesce(from_state, '-'), to_state, row_version, actor_kind, reason_code, reason_text)
                FROM trips.trip_events WHERE trip_id = '{id}' ORDER BY row_version
                """));
    }

    [Fact]
    public async Task The_number_grows_with_every_trip()
    {
        var numbers = new List<long>();
        for (var count = 0; count < 3; count++)
        {
            numbers.Add((await TripRows.ReadAsync(_host, await TripRows.SearchAsync(_host, _clock.GetUtcNow()))).Number);
        }

        Assert.Equal(numbers.Order().Distinct(), numbers);
    }

    [Fact]
    public async Task An_estimate_starts_one_trip_also_when_nobody_asked_before()
    {
        var estimate = Guid.NewGuid();
        await TripRows.SearchAsync(_host, _clock.GetUtcNow(), estimate);

        var refusal = await Assert.ThrowsAsync<AppException>(() => TripRows.SearchAsync(_host, _clock.GetUtcNow(), estimate));

        Assert.Equal("trips.estimate_used", refusal.Error.Code);
        Assert.Equal([1L], await database.QueryAsync<long>($"SELECT count(*) FROM trips.trips WHERE estimate_id = '{estimate}'"));
    }

    [Fact]
    public async Task A_driver_holds_one_trip_also_when_nobody_asked_before()
    {
        var driver = Guid.NewGuid();
        var (first, second) = (await TripRows.SearchAsync(_host, _clock.GetUtcNow()), await TripRows.SearchAsync(_host, _clock.GetUtcNow()));
        await TripRows.TakeAsync(_host, first, TripRows.Accept(driver, _clock.GetUtcNow()));

        var refusal = await Assert.ThrowsAsync<AcceptRefusedException>(
            () => TripRows.TakeAsync(_host, second, TripRows.Accept(driver, _clock.GetUtcNow())));

        Assert.Equal(AcceptOutcome.DriverHoldsAnotherTrip, refusal.Outcome);
        Assert.Equal((TripState.Searching, 2), ((await TripRows.ReadAsync(_host, second)).State, (await TripRows.ReadAsync(_host, second)).RowVersion));
        // A trip that ended is in nobody's way.
        await TripRows.TakeAsync(_host, first, new CancelAct
        {
            Actor = TripActor.Staff(Guid.NewGuid()),
            At = _clock.GetUtcNow(),
            Reason = CancellationReason.AdminSafety,
        });
        await TripRows.TakeAsync(_host, second, TripRows.Accept(driver, _clock.GetUtcNow()));
    }

    [Fact]
    public async Task Who_read_the_trip_before_somebody_else_moved_it_loses_and_saves_nothing()
    {
        var id = await TripRows.SearchAsync(_host, _clock.GetUtcNow());
        await using var scope = _host.Services.CreateAsyncScope();
        var steps = scope.ServiceProvider.GetRequiredService<TripSteps>();

        var refusal = await Assert.ThrowsAsync<AppException>(() => steps.TakeAsync(
            id,
            async _ =>
            {
                // Between the reading and the save of this step.
                await TripRows.TakeAsync(_host, id, TripRows.Accept(Guid.NewGuid(), _clock.GetUtcNow()));
                return TripRows.Accept(Guid.NewGuid(), _clock.GetUtcNow());
            },
            Cancellation));

        Assert.Equal("trips.invalid_transition", refusal.Error.Code);
        Assert.Equal([3L], await database.QueryAsync<long>($"SELECT count(*) FROM trips.trip_events WHERE trip_id = '{id}'"));
        Assert.Equal(1, await EventsAsync(id, "trips.trip.accepted.v1"));
    }

    [Fact]
    public async Task A_note_at_the_same_moment_does_not_stop_a_step()
    {
        var id = await TripRows.SearchAsync(_host, _clock.GetUtcNow());
        await using var scope = _host.Services.CreateAsyncScope();
        var steps = scope.ServiceProvider.GetRequiredService<TripSteps>();
        var tries = 0;

        var trip = await steps.TakeAsync(
            id,
            async _ =>
            {
                if (++tries == 1)
                {
                    // Another version of the same state, as after a report.
                    await database.ExecuteAsync($"UPDATE trips.trips SET row_version = row_version + 1 WHERE id = '{id}'");
                }

                return TripRows.Accept(Guid.NewGuid(), _clock.GetUtcNow());
            },
            Cancellation);

        Assert.Equal((2, TripState.Accepted, 4), (tries, trip.State, trip.RowVersion));
        Assert.Equal(1, await EventsAsync(id, "trips.trip.accepted.v1"));
        Assert.Equal([3L], await database.QueryAsync<long>($"SELECT count(*) FROM trips.trip_events WHERE trip_id = '{id}'"));
    }

    /// <summary>A trip that was led to one of its ends.</summary>
    private async Task<Guid> EndedAsync(TripState state)
    {
        var id = await TripRows.SearchAsync(_host, _clock.GetUtcNow());
        var (driver, now) = (TripActor.Driver(Guid.NewGuid()), _clock.GetUtcNow());
        TripAct[] acts = state switch
        {
            TripState.NoDriverFound => [new EndSearchAct { Actor = TripActor.System, At = now }],
            TripState.Cancelled => [new CancelAct { Actor = TripActor.Staff(Guid.NewGuid()), At = now, Reason = CancellationReason.AdminSafety }],
            _ =>
            [
                TripRows.Accept(driver.AccountId!.Value, now),
                new ArriveAct { Actor = driver, At = now, Place = new(33.05, 36.05) },
                new StartAct { Actor = driver, At = now, IsCodeRight = true },
                new EndAct { Actor = driver, At = now, Fare = TripRows.Fare },
                new CompleteAct { Actor = driver, At = now, Cash = new(TripRows.Fare.Total) },
            ],
        };
        foreach (var act in acts)
        {
            await TripRows.TakeAsync(_host, id, act);
        }

        return id;
    }

    /// <summary>Stores a completed trip once more, with other keys and an invoice number that no trip has yet.</summary>
    private static string Copy(Guid trip) =>
        $"""
        INSERT INTO trips.trips OVERRIDING SYSTEM VALUE
        SELECT (jsonb_populate_record(trip, jsonb_build_object(
            'id', gen_random_uuid(), 'estimate_id', gen_random_uuid(), 'number', (random() * 1e9)::bigint + 1000000, 'invoice_number', 5000))).*
        FROM trips.trips AS trip WHERE id = '{trip}'
        """;

    private async Task AssertSqlAsync(string state, string sql) =>
        Assert.Equal((sql, state), (sql, (await Assert.ThrowsAsync<PostgresException>(() => database.ExecuteAsync(sql))).SqlState));

    private async Task<long> EventsAsync(Guid trip, string name) => Assert.Single(await database.QueryAsync<long>(
        $"SELECT count(*) FROM trips.outbox_events WHERE ordering_key = '{trip}' AND type = '{name}'"));
}
