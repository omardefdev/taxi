using System.Globalization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Persistence.Events;
using Taxi.Shared.Errors;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Staff;

/// <summary>
/// A server with a clock that the test moves, and a database of its own. One class of tests shares it.
/// Every test makes its own accounts, so no test sees what another one did.
/// </summary>
public sealed class StaffServer(PostgresServer postgres) : IAsyncLifetime
{
    private static int _names;

    private TaxiHost _host = null!;

    public TestClock Clock { get; } = new();

    public string Connection { get; private set; } = "";

    internal TaxiHost Host => _host;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        Connection = await postgres.CreateDatabaseAsync();
        _host = Start();
        await _host.MigrateAsync();
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    /// <summary>Another server on the same database, with the same clock.</summary>
    internal TaxiHost Start(Action<IWebHostBuilder>? configure = null) => new(Connection, builder =>
    {
        builder.ConfigureServices(services =>
        {
            services.AddSingleton<TimeProvider>(Clock);
            services.Configure<EventOptions>(events => events.PollInterval = TimeSpan.FromMilliseconds(20));
        });
        configure?.Invoke(builder);
    });

    /// <summary>A database that no server has seen.</summary>
    internal Task<string> NewDatabaseAsync() => postgres.CreateDatabaseAsync();

    /// <summary>A user name that no other test uses.</summary>
    internal static string NewName() => string.Create(CultureInfo.InvariantCulture, $"Staff.{Interlocked.Increment(ref _names)}");

    /// <summary>Calls a service of the server as a request or a command does, in a scope of its own.</summary>
    internal async Task<T> CallAsync<TService, T>(Func<TService, Task<T>> call, TaxiHost? host = null)
        where TService : notnull
    {
        await using var scope = (host ?? _host).Services.CreateAsyncScope();
        return await call(scope.ServiceProvider.GetRequiredService<TService>());
    }

    internal Task CallAsync<TService>(Func<TService, Task> call)
        where TService : notnull => CallAsync<TService, bool>(async service =>
        {
            await call(service);
            return true;
        });

    /// <summary>The identifiers of initial roles.</summary>
    internal async Task<Guid[]> RolesAsync(params string[] names)
    {
        var roles = await CallAsync<IStaffRoles, IReadOnlyList<StaffRoleView>>(service => service.ListAsync(Actor.System, Cancellation));
        return [.. names.Select(name => roles.Single(role => role.Initial == name || role.Name.English == name).Id)];
    }

    /// <summary>A new account that has no password and no second step.</summary>
    internal async Task<NewStaffAccount> CreateAsync(string userName, params string[] roles)
    {
        var form = new StaffAccountForm { UserName = userName, Name = "سارة حداد", Language = Language.Arabic, Roles = await RolesAsync(roles) };
        return await CallAsync<IStaffAccounts, NewStaffAccount>(service => service.CreateAsync(Actor.System, form, Cancellation));
    }

    internal Task<StaffAccountView> ViewAsync(Guid id) =>
        CallAsync<IStaffAccounts, StaffAccountView>(service => service.GetAsync(Actor.System, id, Cancellation));

    /// <summary>The refusal of a call, by its code.</summary>
    internal static async Task<string> CodeOfAsync(Func<Task> call) => (await Assert.ThrowsAsync<AppException>(call)).Error.Code;

    internal Task<List<T>> QueryAsync<T>(string sql) => TestDatabase.QueryAsync<T>(Connection, sql);

    internal async Task ExecuteAsync(string sql) => await QueryAsync<int>(sql + " RETURNING 1");

    /// <summary>A staff member as a service sees the caller, without a session.</summary>
    internal static StaffCaller Caller(Guid accountId, params IEnumerable<string> permissions) => new()
    {
        AccountId = accountId,
        SessionId = Guid.NewGuid(),
        UserName = "tester",
        Name = "Tester",
        Language = Language.English,
        Roles = [],
        Permissions = permissions.ToHashSet(),
    };
}
