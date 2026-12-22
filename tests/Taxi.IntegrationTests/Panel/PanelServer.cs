using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Staff;
using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.Panel;

/// <summary>A server whose panel has the pages of <see cref="ProbePages"/> beside its own.</summary>
public sealed class PanelServer(PostgresServer postgres) : IAsyncLifetime
{
    /// <summary>The address from which every request of a test comes. It is one of those for examples.</summary>
    public const string Address = "203.0.113.7";

    internal StaffServer Staff { get; } = new(postgres, builder =>
    {
        PanelProbe.AddTo(builder, typeof(ProbePages));
        builder.ConfigureServices(services => services.AddTransient<IStartupFilter, FromAddress>());
    });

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

/// <summary>A server in memory has no connection, so nothing says where a request comes from.</summary>
internal sealed class FromAddress : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use((context, rest) =>
        {
            context.Connection.RemoteIpAddress = IPAddress.Parse(PanelServer.Address);
            return rest(context);
        });
        next(app);
    };
}
