using Npgsql;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Staff;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Catalog;
using Taxi.Shared.Staff;
using static Taxi.IntegrationTests.Catalog.CatalogCalls;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>AC-14-j and AC-14-k: a deletion of a record that something uses, and two changes at one moment.</summary>
public sealed class RecordUseTests(RecordUseTests.Server fixture) : IClassFixture<RecordUseTests.Server>
{
    /// <summary>So many pairs are sent. Without the lock the first few of them already break a rule.</summary>
    private const int Rounds = 30;

    private readonly StaffServer _server = fixture.Staff;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_type_that_a_vehicle_has_is_not_deleted()
    {
        var (sedan, economy) = await TypesAsync();
        var first = await _server.AddAsync(VehicleForm(sedan, economy));
        // A vehicle that is switched off keeps its types.
        var second = await _server.AddAsync(VehicleForm(sedan, economy, isActive: false));

        Assert.Equal("catalog.record_in_use 2", await RemoveTypeAsync(economy));
        Assert.Equal("catalog.record_in_use 2", await _server.RefusalAsync<IVehicleTypes>(types => types.RemoveAsync(Actor.System, sedan, 1, Cancellation)));
        Assert.Single(await _server.EntriesAsync(economy));

        Assert.Equal(["", ""], [await RemoveVehicleAsync(first), await RemoveVehicleAsync(second)]);
        Assert.Equal("", await RemoveTypeAsync(economy));
        Assert.Equal("", await _server.RefusalAsync<IVehicleTypes>(types => types.RemoveAsync(Actor.System, sedan, 1, Cancellation)));
        Assert.Contains("catalog.service_type.removed", (await _server.EntriesAsync(economy))[^1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_record_that_another_module_uses_is_not_deleted()
    {
        var (sedan, economy) = await TypesAsync();
        var vehicle = await _server.AddAsync(VehicleForm(sedan, economy));
        var free = await _server.AddAsync(TypeForm());
        fixture.Use.Used[(CatalogRecordKind.Vehicle, vehicle)] = true;
        fixture.Use.Used[(CatalogRecordKind.ServiceType, free)] = true;
        // The same identifier of another kind is another record.
        fixture.Use.Used[(CatalogRecordKind.Zone, economy)] = true;

        Assert.Equal(["catalog.record_in_use", "catalog.record_in_use"], [await RemoveVehicleAsync(vehicle), await RemoveTypeAsync(free)]);
        Assert.Equal((true, true), ((await _server.VehicleAsync(vehicle)).IsActive, (await _server.TypeAsync(free)).IsActive));

        fixture.Use.Used.Clear();
        Assert.Equal(["", "", ""], [await RemoveVehicleAsync(vehicle), await RemoveTypeAsync(free), await RemoveTypeAsync(economy)]);
        Assert.StartsWith("catalog.vehicle.removed plate=T ", (await _server.EntriesAsync(vehicle))[^1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task Every_change_waits_for_the_one_lock_of_the_catalog()
    {
        var (sedan, economy) = await TypesAsync();
        await using var connection = new NpgsqlConnection(_server.Connection);
        await connection.OpenAsync(Cancellation);
        await using var other = await connection.BeginTransactionAsync(Cancellation);
        await using var hold = new NpgsqlCommand(Modules.Catalog.Infrastructure.Records.RecordStore<Modules.Catalog.Domain.Vehicle>.Lock, connection, other);
        await hold.ExecuteNonQueryAsync(Cancellation);

        Task<string>[] changes =
        [
            _server.RefusalAsync<IServiceTypes>(types => types.SwitchAsync(Actor.System, economy, isActive: false, 1, Cancellation)),
            _server.RefusalAsync<IVehicleTypes>(types => types.AddAsync(Actor.System, SeatsForm(), Cancellation)),
            _server.RefusalAsync<IVehicles>(vehicles => vehicles.AddAsync(Actor.System, VehicleForm(sedan, economy), Cancellation)),
        ];

        await EventHost.WaitUntilAsync(async () => await WaitingAsync() == changes.Length);
        Assert.All(changes, change => Assert.False(change.IsCompleted));
        // Whoever only reads does not wait.
        Assert.True((await _server.TypeAsync(economy)).IsActive);

        await other.RollbackAsync(Cancellation);
        Assert.Equal(["", "", ""], await Task.WhenAll(changes));
        Assert.Equal(0, await WaitingAsync());

        async Task<long> WaitingAsync() => (await _server.QueryAsync<long>(
            "SELECT count(*) FROM pg_locks WHERE locktype = 'advisory' AND NOT granted AND database = (SELECT oid FROM pg_database WHERE datname = current_database())"))[0];
    }

    [Fact]
    public async Task A_capacity_and_a_vehicle_that_meet_never_pass_together()
    {
        var (sedan, _) = await TypesAsync();
        var passed = new List<string>();
        for (var round = 0; round < Rounds; round++)
        {
            var type = await _server.AddAsync(TypeForm());
            var answers = await TogetherAsync(
                () => _server.RefusalAsync<IServiceTypes>(types => types.ChangeAsync(Actor.System, type, TypeForm(capacity: 5), 1, Cancellation)),
                () => _server.RefusalAsync<IVehicles>(vehicles => vehicles.AddAsync(Actor.System, VehicleForm(sedan, type), Cancellation)));

            Assert.Single(answers, "");
            Assert.Single(answers, "catalog.capacity_above_seats 1");
            passed.AddRange(answers);
        }

        Assert.Empty(await _server.QueryAsync<Guid>(
            """
            SELECT vehicle.id FROM catalog.vehicles vehicle
            JOIN catalog.service_types service ON service.id = service_type_id JOIN catalog.vehicle_types kind ON kind.id = vehicle_type_id
            WHERE service.capacity > kind.seats
            """));
        Assert.Equal(2 * Rounds, passed.Count);
    }

    [Fact]
    public async Task Two_vehicles_never_take_one_plate_together()
    {
        var (sedan, economy) = await TypesAsync();
        for (var round = 0; round < Rounds; round++)
        {
            var plate = $"P {NewNumber()}";
            var waiting = await _server.AddAsync(VehicleForm(sedan, economy, plate, isActive: false));
            var answers = await TogetherAsync(
                () => _server.RefusalAsync<IVehicles>(vehicles => vehicles.AddAsync(Actor.System, VehicleForm(sedan, economy, plate), Cancellation)),
                () => _server.RefusalAsync<IVehicles>(vehicles => vehicles.SwitchAsync(Actor.System, waiting, isActive: true, 1, Cancellation)));

            Assert.Single(answers, "");
            Assert.Single(answers, "catalog.plate_taken");
        }
    }

    /// <summary>Two calls that begin at the same moment.</summary>
    internal static async Task<string[]> TogetherAsync(params Func<Task<string>>[] calls)
    {
        using var start = new Barrier(calls.Length);
        return await Task.WhenAll(calls.Select(call => Task.Factory.StartNew(
            () =>
            {
                start.SignalAndWait(Cancellation);
                return call();
            },
            Cancellation,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default).Unwrap()));
    }

    private async Task<(Guid VehicleType, Guid ServiceType)> TypesAsync() => (await _server.AddAsync(SeatsForm()), await _server.AddAsync(TypeForm()));

    private Task<string> RemoveTypeAsync(Guid id) => _server.RefusalAsync<IServiceTypes>(types => types.RemoveAsync(Actor.System, id, 1, Cancellation));

    private Task<string> RemoveVehicleAsync(Guid id) => _server.RefusalAsync<IVehicles>(vehicles => vehicles.RemoveAsync(Actor.System, id, 1, Cancellation));

    /// <summary>A server with a played module that uses records.</summary>
    public sealed class Server : IAsyncLifetime
    {
        public Server(PostgresServer postgres) => Staff = new(postgres, builder => builder.ConfigureServices(Use.AddTo));

        internal PlayedUse Use { get; } = new();

        internal StaffServer Staff { get; }

        public ValueTask InitializeAsync() => Staff.InitializeAsync();

        public ValueTask DisposeAsync() => Staff.DisposeAsync();
    }
}
