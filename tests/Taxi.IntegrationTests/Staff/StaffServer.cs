using System.Globalization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Admin.Application;
using Taxi.Persistence.Events;
using Taxi.Shared.Errors;
using Taxi.Shared.Requests;
using Taxi.Shared.Settings;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Staff;

/// <summary>
/// A server with a clock that the test moves, and a database of its own. One class of tests shares it.
/// Every test makes its own accounts, so no test sees what another one did.
/// </summary>
public sealed class StaffServer(PostgresServer postgres) : IAsyncLifetime
{
    private readonly Action<IWebHostBuilder>? _always;

    /// <param name="postgres">The database server of the run.</param>
    /// <param name="always">What every host of this server gets.</param>
    internal StaffServer(PostgresServer postgres, Action<IWebHostBuilder> always)
        : this(postgres) => _always = always;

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

    public async ValueTask DisposeAsync()
    {
        await _host.DisposeAsync();
        await DatabasePools.CloseAsync(Connection);
    }

    /// <summary>Another server on the same database, with the same clock.</summary>
    internal TaxiHost Start(Action<IWebHostBuilder>? configure = null) => new(Connection, builder =>
    {
        builder.ConfigureServices(services =>
        {
            services.AddSingleton<TimeProvider>(Clock);
            services.Configure<EventOptions>(events => events.PollInterval = TimeSpan.FromMilliseconds(20));
        });
        _always?.Invoke(builder);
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

    internal Task CallAsync<TService>(Func<TService, Task> call, TaxiHost? host = null)
        where TService : notnull => CallAsync<TService, bool>(
        async service =>
        {
            await call(service);
            return true;
        },
        host);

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

    /// <summary>A password that nobody else has, so that a search for it finds only this one.</summary>
    internal static string NewPassword() => "pass " + Guid.NewGuid().ToString("N");

    /// <summary>An account whose owner has finished the setup.</summary>
    internal async Task<Person> JoinAsync(params string[] roles)
    {
        var userName = NewName();
        var account = await CreateAsync(userName, roles);
        return await SetUpAsync(account.Id, userName, account.Link.Token, NewPassword());
    }

    /// <summary>Sets up both parts through a link.</summary>
    internal async Task<Person> SetUpAsync(Guid id, string userName, string token, string password)
    {
        var begun = await BeginAsync(token, password, password);
        Assert.Equal(StaffSetupState.AppNeeded, begun!.State);
        var app = new AuthenticatorApp(begun.Secret!);
        var done = await FinishAsync(token, begun.Proof!, app.Code());
        Assert.Equal(StaffSetupState.Done, done!.State);
        return new() { Id = id, UserName = userName, Password = password, App = app, RecoveryCodes = done.RecoveryCodes };
    }

    internal Task<StaffSetupAnswer?> BeginAsync(string? token, string? password, string? again = null, string? code = null) =>
        CallAsync<IStaffSetup, StaffSetupAnswer?>(service => service.BeginAsync(
            token, new() { Password = password, PasswordAgain = again, Code = code, Language = Language.Arabic }, Cancellation));

    internal Task<StaffSetupAnswer?> FinishAsync(string? token, StaffProof proof, string? code, Language language = Language.Arabic) =>
        CallAsync<IStaffSetup, StaffSetupAnswer?>(service => service.FinishAsync(token, proof, code, language, Cancellation));

    internal Task<StaffSetup?> FindSetupAsync(string? token) =>
        CallAsync<IStaffSetup, StaffSetup?>(service => service.FindAsync(token, Cancellation));

    internal async Task<string> NewLinkAsync(Guid id) =>
        (await CallAsync<IStaffAccounts, SetupLink>(service => service.CreateSetupLinkAsync(Actor.System, id, Cancellation))).Token;

    internal Task<StaffProof?> PasswordAsync(string? userName, string? password, TaxiHost? host = null) =>
        CallAsync<IStaffSignIn, StaffProof?>(service => service.CheckPasswordAsync(userName, password, Cancellation), host);

    internal Task<Guid?> CodeAsync(StaffProof proof, string? code, TaxiHost? host = null) =>
        CallAsync<IStaffSignIn, Guid?>(service => service.CheckCodeAsync(proof, code, Cancellation), host);

    /// <summary>Both steps. Null when one of them is refused.</summary>
    internal async Task<Guid?> SignInAsync(Person person, string? password = null, string? code = null, TaxiHost? host = null) =>
        await PasswordAsync(person.UserName, password ?? person.Password, host) is { } proof
            ? await CodeAsync(proof, code ?? person.App.Code(), host)
            : null;

    /// <summary>
    /// What the module has recorded about an account, in the order of the alphabet, because the clock of
    /// the test stands still: the action, and the fields with the values before and after. It reads the
    /// outbox, so it does not wait for the log.
    /// </summary>
    internal async Task<List<string>> RecordedAsync(string subjectId, string module = "identity") =>
        [.. (await QueryAsync<string>(
            $"""
            SELECT concat_ws(' ', body ->> 'action', (
                SELECT string_agg(concat(
                    change ->> 'field', '=',
                    (SELECT string_agg(value, ',') FROM jsonb_array_elements_text(change -> 'before') AS value), '>',
                    (SELECT string_agg(value, ',') FROM jsonb_array_elements_text(change -> 'after') AS value)), ' ')
                FROM jsonb_array_elements(body -> 'changes') AS change))
            FROM {module}.outbox_events
            WHERE type = '{module}.audit.recorded.v1' AND body ->> 'subjectId' = '{subjectId}'
            """)).Order(StringComparer.Ordinal)];

    internal Task<StaffAccountView> ViewAsync(Guid id) =>
        CallAsync<IStaffAccounts, StaffAccountView>(service => service.GetAsync(Actor.System, id, Cancellation));

    /// <summary>The refusal of a call, by its code.</summary>
    internal static async Task<string> CodeOfAsync(Func<Task> call) => (await Assert.ThrowsAsync<AppException>(call)).Error.Code;

    /// <summary>Changes a setting of the whole system. This server uses the new value at once.</summary>
    internal async Task ChangeSettingAsync(Setting setting, string value)
    {
        var version = (await QueryAsync<long>($"SELECT row_version FROM admin.settings WHERE key = '{setting.Key}' AND scope = 'global'")).SingleOrDefault();
        await CallAsync<SettingService>(service => service.ChangeAsync(new(setting.Key, "global", value, version), Cancellation));
    }

    internal Task<List<T>> QueryAsync<T>(string sql) => TestDatabase.QueryAsync<T>(Connection, sql);

    internal async Task ExecuteAsync(string sql) => await QueryAsync<int>(sql + " RETURNING 1");

    /// <summary>A staff member as a service sees the caller, without a session.</summary>
    internal static StaffCaller Caller(Guid accountId, params IEnumerable<string> permissions) => Caller(accountId, permissions, "tester");

    internal static StaffCaller Caller(Guid accountId, IEnumerable<string> permissions, string userName) => new()
    {
        AccountId = accountId,
        SessionId = Guid.NewGuid(),
        UserName = userName,
        Name = "Tester",
        Language = Language.English,
        Roles = [],
        Permissions = permissions.ToHashSet(),
    };
}
