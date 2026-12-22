using Microsoft.AspNetCore.Hosting;
using Taxi.IntegrationTests.Staff;
using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.Panel;

/// <summary>A server whose panel has the pages of <see cref="ProbePages"/> beside its own.</summary>
public sealed class PanelServer(PostgresServer postgres) : IAsyncLifetime
{
    internal StaffServer Staff { get; } = new(postgres, builder => PanelProbe.AddTo(builder, typeof(ProbePages)));

    internal TaxiHost Host => Staff.Host;

    public ValueTask InitializeAsync() => Staff.InitializeAsync();

    public ValueTask DisposeAsync() => Staff.DisposeAsync();

    /// <summary>Somebody with a role, and the browser in which this person has signed in.</summary>
    internal async Task<(Person Person, Browser Browser)> SignInAsync(params string[] roles)
    {
        var person = await Staff.JoinAsync(roles);
        return (person, await BrowserOfAsync(person));
    }

    internal async Task<Browser> BrowserOfAsync(Person person, TaxiHost? host = null) =>
        Browser.Of(host ?? Host, (await Staff.SignInAsync(person, host: host))!.Value);
}
