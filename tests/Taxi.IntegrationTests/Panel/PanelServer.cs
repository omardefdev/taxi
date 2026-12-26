using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Staff;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Maps;
using Taxi.Shared.Panel;
using Taxi.Shared.Staff;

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

    /// <summary>Somebody whose only role has exactly these permissions.</summary>
    internal async Task<(Person Person, Browser Browser)> SignInWithAsync(params string[] permissions)
    {
        var name = "Role " + Guid.NewGuid().ToString("N")[..8];
        await Staff.CallAsync<IStaffRoles, Guid>(roles => roles.CreateAsync(
            Actor.System, new("دور " + name, name, permissions), TestContext.Current.CancellationToken));
        return await SignInAsync(name);
    }

    /// <summary>A record of the kind that has its list at an address.</summary>
    internal async Task<Guid> AddRecordAsync(string address) => address switch
    {
        PanelRoutes.ServiceTypes => await Staff.AddAsync(CatalogCalls.TypeForm()),
        PanelRoutes.VehicleTypes => await Staff.AddAsync(CatalogCalls.SeatsForm()),
        PanelRoutes.Vehicles => await Staff.AddAsync(CatalogCalls.VehicleForm(
            await AddRecordAsync(PanelRoutes.VehicleTypes), await AddRecordAsync(PanelRoutes.ServiceTypes))),
        PanelRoutes.Zones => await Staff.AddAsync(CatalogCalls.ZoneForm([new(33.5, 36.2), new(33.6, 36.2), new(33.6, 36.3)])),
        PanelRoutes.FareRules => await Staff.AddAsync(CatalogCalls.RuleForm(await AddRecordAsync(PanelRoutes.ServiceTypes))),
        PanelRoutes.Places => await AddPlaceAsync("مكان " + CatalogCalls.NewNumber()),
        _ => throw new ArgumentOutOfRangeException(nameof(address)),
    };

    /// <summary>A place of the company.</summary>
    internal Task<Guid> AddPlaceAsync(string arabic, string? english = null, double lat = 33.5, double lng = 36.2) =>
        Staff.CallAsync<IPlaces, Guid>(places => places.AddAsync(
            Actor.System, new() { NameArabic = arabic, NameEnglish = english, Point = new(lat, lng) }, TestContext.Current.CancellationToken));

    /// <summary>The refused pages of a person, with what was missing.</summary>
    internal async Task<List<string>> RefusalsAsync(Person person) =>
        [.. (await Staff.QueryAsync<string>(
            $"""
            SELECT concat_ws(' ', body ->> 'subjectId', (
                SELECT string_agg(concat(change ->> 'field', '=>', (SELECT string_agg(value, ',') FROM jsonb_array_elements_text(change -> 'after') AS value)), ' ')
                FROM jsonb_array_elements(body -> 'changes') AS change))
            FROM admin.outbox_events WHERE body ->> 'action' = 'admin.access.refused' AND body ->> 'actorId' = '{person.Id}'
            """)).Order(StringComparer.Ordinal)];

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
