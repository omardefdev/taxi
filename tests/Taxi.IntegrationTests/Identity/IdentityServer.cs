using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Identity.Application;
using Taxi.Shared.Api;
using Taxi.Shared.Identity;
using Taxi.Shared.Requests;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Identity;

/// <summary>
/// A server with a clock that the test moves, and a database of its own. One class of tests shares
/// it. Every test uses its own phone numbers, so no test sees what another one did.
/// </summary>
public sealed class IdentityServer(PostgresServer postgres) : IAsyncLifetime
{
    private static int _phones;

    private TaxiHost _host = null!;

    public TestClock Clock { get; } = new();

    public string Connection { get; private set; } = "";

    internal TaxiHost Host => _host;

    /// <summary>What every host of this server gets.</summary>
    internal Action<IWebHostBuilder>? Always { get; init; }

    /// <summary>Whether the documents have their samples. A test of a document without any version switches it off.</summary>
    internal bool HasSamples { get; init; } = true;

    /// <summary>What only the first host gets.</summary>
    internal Action<IWebHostBuilder>? First { get; init; }

    /// <summary>The accounts that have an open trip, as the module Trips will know one day.</summary>
    internal OpenTrips Trips { get; } = new();

    public async ValueTask InitializeAsync()
    {
        Connection = await postgres.CreateDatabaseAsync();
        _host = Start(First);
        await _host.MigrateAsync(HasSamples);
    }

    public async ValueTask DisposeAsync()
    {
        await _host.DisposeAsync();
        await DatabasePools.CloseAsync(Connection);
    }

    /// <summary>Another server on the same database, with the same clock.</summary>
    internal TaxiHost Start(Action<IWebHostBuilder>? configure = null) => new(Connection, builder =>
    {
        ProbeModule.AddTo(builder, Map);
        builder.ConfigureServices(services =>
        {
            services.AddSingleton<TimeProvider>(Clock);
            services.AddSingleton<IOpenTrips>(Trips);
        });
        Always?.Invoke(builder);
        configure?.Invoke(builder);
    });

    /// <summary>A number that no other test uses.</summary>
    internal static string NewPhone() =>
        string.Create(CultureInfo.InvariantCulture, $"+9639{Interlocked.Increment(ref _phones):D8}");

    internal AppUser Rider(string? phone = null, string language = "ar") => new(this, "rider", phone ?? NewPhone(), language);

    /// <summary>The app of a driver whose account staff created.</summary>
    internal async Task<AppUser> DriverAsync(string? phone = null)
    {
        var driver = new AppUser(this, "driver", phone ?? NewPhone(), "ar");
        await AddDriverAsync(driver.Phone);
        return driver;
    }

    internal async Task<Guid> AddDriverAsync(string phone, string name = "سامر حداد")
    {
        await using var scope = _host.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IDriverAccounts>()
            .CreateAsync(phone, name, Language.Arabic, TestContext.Current.CancellationToken);
    }

    /// <summary>Does what the step will do that blocks a rider or suspends a driver.</summary>
    internal async Task BlockAsync(AppUser user)
    {
        var (table, state, kind) = user.IsRider ? ("riders", "Blocked", AccountKind.Rider) : ("drivers", "Suspended", AccountKind.Driver);
        var account = await AccountOfAsync(user);
        await using var scope = _host.Services.CreateAsyncScope();
        var sessions = scope.ServiceProvider.GetRequiredService<Sessions>();
        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().RunAsync<bool>(
            null,
            async () =>
            {
                await QueryAsync<Guid>($"UPDATE identity.{table} SET state = '{state}' WHERE id = '{account}' RETURNING id");
                await sessions.EndAllAsync(kind, account, SessionEndReason.AccountBlocked, TestContext.Current.CancellationToken);
                return true;
            },
            TestContext.Current.CancellationToken);
    }

    internal async Task<Guid> AccountOfAsync(AppUser user) => Assert.Single(await QueryAsync<Guid>(
        $"SELECT id FROM identity.{(user.IsRider ? "riders" : "drivers")} WHERE phone = '{user.Phone}'"));

    /// <summary>Publishes a version of a document, as the page of PLAN-39 will do.</summary>
    internal Task AddDocumentAsync(string type, int number, DateTimeOffset inForceFrom, bool isSample = false) => QueryAsync<int>(
        $"""
        INSERT INTO identity.documents (id, type, number, text_arabic, text_english, in_force_from, is_sample, created_at)
        VALUES (gen_random_uuid(), '{type}', {number}, 'نص {number}', 'Text {number}', '{inForceFrom:O}', {isSample}, now()) RETURNING 1
        """);

    internal Task<List<T>> QueryAsync<T>(string sql) => TestDatabase.QueryAsync<T>(Connection, sql);

    /// <summary>Sends a statement that answers nothing.</summary>
    internal async Task ExecuteAsync(string sql)
    {
        await using var command = DatabasePools.Of(Connection).CreateCommand(sql);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>What later plans bring: paths of a rider, of a driver, and of both.</summary>
    private static void Map(IEndpointRouteBuilder endpoints)
    {
        var api = endpoints.MapApi();
        foreach (var path in (string[])["/rider/caller", "/driver/caller", "/trips/caller", "/public/caller", "/webhooks/caller", "/auth/caller"])
        {
            api.MapGet(path, WhoCalls);
        }

        api.MapGet("/catalog/for-riders", WhoCalls).ForRiders();
        api.MapGet("/catalog/for-drivers", WhoCalls).ForDrivers();
        api.MapGet("/catalog/open", WhoCalls).OpenWhileRegistering();
        api.MapGet("/public/with-session", WhoCalls).RequireSession();
    }

    private static Ok<CallerAnswer> WhoCalls(IRequestContext request) => TypedResults.Ok(new CallerAnswer(request.Caller));

    private sealed record CallerAnswer(Caller? Caller);
}

internal sealed class OpenTrips : IOpenTrips
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<Guid, Guid> _accounts = new();

    public void Open(Guid accountId) => _accounts[accountId] = Guid.NewGuid();

    public void Close(Guid accountId) => _accounts.TryRemove(accountId, out _);

    public Task<bool> HasOpenTripAsync(AccountKind kind, Guid accountId, CancellationToken cancellationToken) =>
        Task.FromResult(_accounts.ContainsKey(accountId));

    public Task<IReadOnlyDictionary<Guid, Guid>> FindHeldTripsAsync(IReadOnlyCollection<Guid> drivers, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<Guid, Guid>>(
            _accounts.Where(account => drivers.Contains(account.Key)).ToDictionary(account => account.Key, account => account.Value));
}
