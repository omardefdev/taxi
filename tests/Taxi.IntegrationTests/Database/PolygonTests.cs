using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Persistence;
using Taxi.Shared.Primitives;

namespace Taxi.IntegrationTests.Database;

/// <summary>AC-14-e: how a polygon is stored, and the questions that the database answers about it.</summary>
public sealed class PolygonTests(TestDatabase database) : IClassFixture<TestDatabase>, IAsyncLifetime
{
    /// <summary>Six corners around the middle of Aleppo, against the clock.</summary>
    private static readonly GeoPoint[] Six =
        [new(36.17, 37.1), new(36.17, 37.17), new(36.2, 37.2), new(36.23, 37.17), new(36.23, 37.100001), new(36.2, 37.07)];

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
    public async Task A_polygon_has_its_exact_type_and_comes_back_as_it_was_stored()
    {
        await AddAsync(("one", Six), ("other", [.. Six.Reverse()]));

        Assert.Equal(
            ["geography(Polygon,4326)"],
            await database.QueryAsync<string>(
                "SELECT format_type(atttypid, atttypmod) FROM pg_attribute WHERE attrelid = 'probe.probe_areas'::regclass AND attname = 'border'"));
        Assert.Equal(new GeoPolygon(Six), (await ReadAsync(areas => areas.Where(area => area.DisplayName == "one"))).Border);
        Assert.Equal(new GeoPolygon(Six.Reverse()), (await ReadAsync(areas => areas.Where(area => area.DisplayName == "other"))).Border);
        Assert.Equal(
            ["POLYGON((37.1 36.17,37.17 36.17,37.2 36.2,37.17 36.23,37.100001 36.23,37.07 36.2,37.1 36.17))"],
            await database.QueryAsync<string>("SELECT ST_AsText(border) FROM probe.probe_areas WHERE display_name = 'one'"));
    }

    [Fact]
    public async Task Reading_a_polygon_changes_nothing()
    {
        await AddAsync(("one", Six));
        await using var scope = _host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ProbeDbContext>();

        var area = await context.ProbeAreas.SingleAsync(Cancellation);
        Assert.False(context.ChangeTracker.HasChanges());
        area.Border = new(Six);
        Assert.False(context.ChangeTracker.HasChanges());
        area.Border = new(Six.Skip(1));
        Assert.True(context.ChangeTracker.HasChanges());
    }

    [Fact]
    public async Task Both_directions_give_the_same_answer_and_the_border_belongs_to_the_polygon()
    {
        await AddAsync(("one", Six), ("other", [.. Six.Reverse()]));
        string[] both = ["one", "other"];

        Assert.Equal(both, await CoveringAsync(new(36.202, 37.134)));
        Assert.All(Six, corner => Assert.Equal(both, CoveringAsync(corner).GetAwaiter().GetResult()));
        Assert.Empty(await CoveringAsync(new(36.202, 37.3)));
        // The other side of the earth, which a sphere can take for the inside.
        Assert.Empty(await CoveringAsync(new(-36.2, -142.9)));
        // A side on the earth bends to the north. Its flat middle lies inside on the northern side, and 0.6 m
        // outside on the southern one.
        Assert.Equal(both, await CoveringAsync(new(36.23, 37.135)));
        Assert.Empty(await CoveringAsync(new(36.17, 37.135)));
    }

    [Fact]
    public async Task No_point_of_a_shared_side_is_lost_between_two_polygons()
    {
        // Sides in many directions, of up to 700 metres. With ST_Covers, and with a distance of zero, more than
        // 1,000 of these points lie in neither polygon. On longer sides there are far fewer of them.
        await database.ExecuteAsync(
            """
            SELECT setseed(0.14);
            CREATE TABLE probe.sides AS
            SELECT side, x1, y1, x2, y2 FROM (
                SELECT side, round((36 + random() * 5)::numeric, 6) x1, round((32.5 + random() * 4)::numeric, 6) y1, random() a, random() b
                FROM generate_series(1, 400) side) s,
            LATERAL (SELECT round(x1 + ((a - 0.5) * 0.01)::numeric, 6) x2, round(y1 + ((b - 0.5) * 0.01)::numeric, 6) y2) t;
            INSERT INTO probe.probe_areas (id, display_name, border)
            SELECT gen_random_uuid(), side || turn::text, ST_GeomFromText(format('POLYGON((%s %s,%s %s,%s %s,%s %s))', x1, y1, x2, y2,
                round((x1 + x2) / 2 - turn * (y2 - y1), 6), round((y1 + y2) / 2 + turn * (x2 - x1), 6), x1, y1), 4326)::geography
            FROM probe.sides, (VALUES (1), (-1)) v(turn);
            CREATE TABLE probe.points AS
            SELECT side, ST_LineInterpolatePoint(ST_MakeLine(ST_Point(x1, y1, 4326), ST_Point(x2, y2, 4326))::geography, step / 50.0) AS point
            FROM probe.sides, generate_series(0, 50) step
            """);

        await using var scope = _host.Services.CreateAsyncScope();
        var question = scope.ServiceProvider.GetRequiredService<ProbeDbContext>().ProbeAreas
            .Where(area => GeoPolygons.Covers(area.Border, new GeoPoint(1, 2))).ToQueryString();
        // The same question as a query asks it, for every point at once.
        var condition = question[(question.IndexOf("WHERE ", StringComparison.Ordinal) + 6)..].Replace("p.border", "area.border", StringComparison.Ordinal);
        Assert.StartsWith("st_dwithin(area.border, ", condition, StringComparison.Ordinal);
        condition = $"{condition[..condition.IndexOf(',', StringComparison.Ordinal)]}, points.point{condition[condition.LastIndexOf(',')..]}";
        Assert.Equal(
            [0L],
            await database.QueryAsync<long>(
                $"""
                SELECT count(*) FROM probe.points WHERE NOT EXISTS (
                    SELECT FROM probe.probe_areas area WHERE area.display_name IN (points.side || '1', points.side || '-1') AND {condition})
                """));
        Assert.Equal([20_400L], await database.QueryAsync<long>("SELECT count(*) FROM probe.points"));
    }

    [Fact]
    public async Task Two_polygons_overlap_when_they_share_more_than_a_border()
    {
        GeoPoint south = new(36.171111, 37.151234), north = new(36.232345, 37.163217), onTheSide = new(36.201728, 37.157226);
        GeoPoint southEast = new(36.17, 37.22), northEast = new(36.24, 37.22);
        await AddAsync(
            ("a corner", [north, new(36.25, 37.2), new(36.26, 37.16)]),
            ("a side", [south, southEast, northEast, north]),
            ("a side with one more corner", [south, southEast, northEast, north, onTheSide]),
            ("a strip of 40 cm", [new(south.Lat, south.Lng - 0.000004), southEast, northEast, north]),
            ("far away", [new(33, 36), new(33.1, 36), new(33.1, 36.1)]),
            ("inside", [new(36.18, 37.11), new(36.18, 37.12), new(36.19, 37.12)]),
            ("the same", [new(36.17, 37.1), south, north, new(36.23, 37.1)]));
        GeoPolygon west = new(new(36.17, 37.1), south, north, new(36.23, 37.1));

        Assert.Equal(
            ["a strip of 40 cm", "inside", "the same"],
            (await ListAsync(areas => areas.Where(area => GeoPolygons.Overlap(area.Border, west)).Select(area => area.DisplayName))).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task The_area_and_the_middle_are_measured_on_the_earth()
    {
        await AddAsync(("one", Six), ("other", [.. Six.Reverse()]));

        var found = await ListAsync(areas => areas
            .OrderBy(area => area.DisplayName)
            .Select(area => new { SquareMetres = GeoPolygons.SquareMetres(area.Border), Middle = GeoPolygons.MiddleOf(area.Border) }));

        // 6.3 km and 11.7 km wide, 6.7 km high.
        Assert.All(found, one => Assert.InRange(one.SquareMetres, 59_800_000, 60_000_000));
        Assert.All(found, one => Assert.InRange(one.Middle.MetresTo(new(36.2, 37.135)), 0, 20));
        Assert.Equal(found[0].SquareMetres, found[1].SquareMetres, tolerance: 0.001);
    }

    private Task<List<string>> CoveringAsync(GeoPoint point) => ListAsync(
        areas => areas.Where(area => GeoPolygons.Covers(area.Border, point)).OrderBy(area => area.DisplayName).Select(area => area.DisplayName));

    private async Task<ProbeArea> ReadAsync(Func<IQueryable<ProbeArea>, IQueryable<ProbeArea>> question) => Assert.Single(await ListAsync(question));

    private async Task<List<T>> ListAsync<T>(Func<IQueryable<ProbeArea>, IQueryable<T>> question)
    {
        await using var scope = _host.Services.CreateAsyncScope();
        return await question(scope.ServiceProvider.GetRequiredService<ProbeDbContext>().ProbeAreas.AsNoTracking()).ToListAsync(Cancellation);
    }

    private async Task AddAsync(params (string Name, GeoPoint[] Corners)[] areas)
    {
        await using var scope = _host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ProbeDbContext>();
        context.AddRange(areas.Select(area => new ProbeArea { Id = Guid.CreateVersion7(), DisplayName = area.Name, Border = new(area.Corners) }));
        await context.SaveChangesAsync(Cancellation);
    }
}
