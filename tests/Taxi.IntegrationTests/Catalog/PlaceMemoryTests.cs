using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Staff;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Catalog.Application.Places;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>AC-11-o: how soon a changed table is found. Two servers share one database and one clock.</summary>
public sealed class PlaceMemoryTests(StaffServer server) : IClassFixture<StaffServer>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_new_place_is_found_at_once_in_its_process_and_after_30_seconds_in_another_one()
    {
        await using var here = server.Start();
        await using var there = server.Start();
        Assert.Equal((0, 0), (await CountAsync(here), await CountAsync(there)));

        var id = await server.CallAsync<IPlaces, Guid>(places => places.AddAsync(Actor.System, Form("مكتب"), Cancellation), here);
        Assert.Equal((1, 0), (await CountAsync(here), await CountAsync(there)));

        server.Clock.Advance(TimeSpan.FromSeconds(30));
        Assert.Equal(0, await CountAsync(there));
        server.Clock.Advance(TimeSpan.FromMilliseconds(1));
        Assert.Equal(1, await CountAsync(there));

        // The same for a changed name and for a place that goes.
        await server.CallAsync<IPlaces>(places => places.ChangeAsync(Actor.System, id, Form("موقف"), 1, Cancellation), here);
        Assert.Equal(("موقف", "مكتب"), (await NameAsync(here), await NameAsync(there)));
        await server.CallAsync<IPlaces>(places => places.RemoveAsync(Actor.System, id, Cancellation), here);
        Assert.Equal((0, 1), (await CountAsync(here), await CountAsync(there)));
        await server.CallAsync<IPlaces, NewPlaces>(places => places.AddMissingAsync(Actor.System, [Form("أول"), Form("ثان")], Cancellation), here);
        Assert.Equal((2, 1), (await CountAsync(here), await CountAsync(there)));

        // A clock that goes back keeps no old copy.
        server.Clock.Advance(TimeSpan.FromSeconds(-5));
        Assert.Equal(2, await CountAsync(there));
    }

    [Fact]
    public async Task Many_searches_at_once_read_the_table_once()
    {
        await using var host = server.Start();
        var memory = host.Services.GetRequiredService<IPlaceMemory>();

        var copies = await Task.WhenAll(Enumerable.Range(0, 50).Select(_ => Task.Run(async () => await memory.GetAsync(Cancellation))));

        Assert.All(copies, copy => Assert.Same(copies[0], copy));
    }

    private static PlaceForm Form(string name) => new() { NameArabic = name, Point = new GeoPoint(33.5, 36.3) };

    private static async Task<int> CountAsync(TaxiHost host) =>
        (await host.Services.GetRequiredService<IPlaceMemory>().GetAsync(Cancellation)).Count;

    private static async Task<string> NameAsync(TaxiHost host) =>
        Assert.Single(await host.Services.GetRequiredService<IPlaceMemory>().GetAsync(Cancellation)).NameIn(Language.Arabic);
}
