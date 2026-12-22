using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Persistence;
using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;

namespace Taxi.IntegrationTests.Database;

/// <summary>What every context of a module gets from <see cref="ModuleDbContext"/>.</summary>
public sealed class ConventionTests(TestDatabase database) : IClassFixture<TestDatabase>, IAsyncLifetime
{
    private static readonly DateTimeOffset Noon = new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
    private static readonly GeoPoint Damascus = new(33.513807, 36.276528);
    private static readonly GeoPoint Aleppo = new(36.199000, 37.162700);

    private readonly TaxiHost _host = new(database.Connection, builder => builder.ConfigureServices(
        services => services.AddModuleDbContext<ProbeDbContext>(ProbeDbContext.Module)));

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await database.ExecuteAsync("DROP SCHEMA IF EXISTS probe CASCADE");
        await ProbeDbContext.CreateTablesAsync(_host.Services);
    }

    public async ValueTask DisposeAsync() => await _host.DisposeAsync();

    [Fact]
    public async Task Names_are_in_snake_case_and_times_and_keys_have_their_types()
    {
        var columns = await database.QueryAsync<string>(
            """
            SELECT table_schema || '.' || table_name || '.' || column_name || ' ' || udt_name || ' ' || is_nullable
                || coalesce(' ' || column_default, '')
            FROM information_schema.columns WHERE table_schema = 'probe' AND table_name = 'probe_records'
            ORDER BY column_name COLLATE "C"
            """);

        Assert.Equal(
            [
                "probe.probe_records.display_name text NO",
                "probe.probe_records.fare_amount numeric YES",
                "probe.probe_records.fare_currency bpchar YES",
                "probe.probe_records.happened_at timestamptz NO",
                "probe.probe_records.id uuid NO",
                "probe.probe_records.pickup geography YES",
                "probe.probe_records.row_version int8 NO",
            ],
            columns);
        Assert.Equal(
            ["pk_probe_records"],
            await database.QueryAsync<string>(
                "SELECT conname::text FROM pg_constraint WHERE conrelid = 'probe.probe_records'::regclass AND contype = 'p'"));
    }

    [Fact]
    public async Task Money_and_a_place_have_the_exact_types_of_the_build_plan()
    {
        Assert.Equal(
            ["numeric(18,2)", "character(3)", "geography(Point,4326)"],
            await database.QueryAsync<string>(
                """
                SELECT format_type(atttypid, atttypmod) FROM pg_attribute
                WHERE attrelid = 'probe.probe_records'::regclass AND attname IN ('fare_amount', 'fare_currency', 'pickup')
                ORDER BY attname COLLATE "C"
                """));
    }

    [Fact]
    public async Task Money_and_a_place_come_back_as_they_were_stored()
    {
        var id = await AddAsync(Noon, record =>
        {
            record.Fare = new Money(15000.5m, "SYP");
            record.Pickup = Damascus;
        });
        var empty = await AddAsync(Noon);

        await using var scope = _host.Services.CreateAsyncScope();
        var stored = await Context(scope).ProbeRecords.SingleAsync(record => record.Id == id, Cancellation);
        var without = await Context(scope).ProbeRecords.SingleAsync(record => record.Id == empty, Cancellation);

        Assert.Equal(new Money(15000.50m, "SYP"), stored.Fare);
        Assert.Equal(Damascus, stored.Pickup);
        Assert.Null(without.Fare);
        Assert.Null(without.Pickup);
        Assert.Equal(["15000.50 SYP POINT(36.276528 33.513807)"], await database.QueryAsync<string>(
            $"SELECT concat_ws(' ', fare_amount, fare_currency, ST_AsText(pickup)) FROM probe.probe_records WHERE id = '{id}'"));
    }

    [Fact]
    public async Task The_distance_of_two_known_places_is_right_in_metres()
    {
        var id = await AddAsync(Noon, record => record.Pickup = Damascus);

        await using var scope = _host.Services.CreateAsyncScope();
        var distance = await Context(scope).ProbeRecords
            .Where(record => record.Id == id && GeoPoints.DistanceMetres(record.Pickup!, Aleppo) > 300_000)
            .Select(record => GeoPoints.DistanceMetres(record.Pickup!, Aleppo))
            .SingleAsync(Cancellation);

        // Damascus to Aleppo. On a sphere the haversine formula gives 309.3 km, and 258.8 km with
        // latitude and longitude in the wrong order. The ellipsoid differs by less than 0.5 percent.
        Assert.InRange(distance, 307_800, 310_900);
    }

    [Fact]
    public async Task A_time_with_another_offset_is_stored_as_the_same_moment_in_utc()
    {
        var id = await AddAsync(Noon.ToOffset(TimeSpan.FromHours(3)));

        await using var scope = _host.Services.CreateAsyncScope();
        var stored = await Context(scope).ProbeRecords.SingleAsync(record => record.Id == id, Cancellation);

        Assert.Equal(Noon, stored.HappenedAt);
        Assert.Equal(TimeSpan.Zero, stored.HappenedAt.Offset);
    }

    [Fact]
    public async Task The_row_version_starts_at_one_and_rises_by_one_with_every_update()
    {
        var id = await AddAsync(Noon);
        foreach (var name in (string[])["second", "third"])
        {
            await using var scope = _host.Services.CreateAsyncScope();
            var record = await Context(scope).ProbeRecords.SingleAsync(item => item.Id == id, Cancellation);
            record.DisplayName = name;
            await Context(scope).SaveChangesAsync(Cancellation);
        }

        Assert.Equal([3L], await database.QueryAsync<long>($"SELECT row_version FROM probe.probe_records WHERE id = '{id}'"));
    }

    [Fact]
    public async Task A_stale_update_fails_with_version_conflict_and_changes_nothing()
    {
        var id = await AddAsync(Noon);
        await using var first = _host.Services.CreateAsyncScope();
        await using var second = _host.Services.CreateAsyncScope();
        var winner = await Context(first).ProbeRecords.SingleAsync(item => item.Id == id, Cancellation);
        var loser = await Context(second).ProbeRecords.SingleAsync(item => item.Id == id, Cancellation);
        winner.DisplayName = "winner";
        loser.DisplayName = "loser";

        await Context(first).SaveChangesAsync(Cancellation);
        var failure = await Assert.ThrowsAsync<AppException>(() => Context(second).SaveChangesAsync(Cancellation));

        Assert.Same(CommonErrors.VersionConflict, failure.Error);
        Assert.Equal(["winner"], await database.QueryAsync<string>($"SELECT display_name FROM probe.probe_records WHERE id = '{id}'"));
    }

    private static ProbeDbContext Context(AsyncServiceScope scope) => scope.ServiceProvider.GetRequiredService<ProbeDbContext>();

    private async Task<Guid> AddAsync(DateTimeOffset time, Action<ProbeRecord>? change = null)
    {
        await using var scope = _host.Services.CreateAsyncScope();
        var record = new ProbeRecord { Id = Guid.CreateVersion7(), DisplayName = "first", HappenedAt = time };
        change?.Invoke(record);
        Context(scope).ProbeRecords.Add(record);
        await Context(scope).SaveChangesAsync(Cancellation);
        return record.Id;
    }
}
