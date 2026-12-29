using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.OpenApi;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Messaging.Application.Realtime;
using Taxi.Shared;
using Taxi.Shared.Json;
using Taxi.Shared.Primitives;
using Taxi.Shared.Realtime;

namespace Taxi.IntegrationTests.Realtime;

/// <summary>The description of the channel, and its copy in the repository (AC-08-h).</summary>
public sealed class RealtimeDescriptionTests
{
    [Fact]
    public async Task The_file_in_the_repository_is_what_the_server_describes()
    {
        await using var host = new TaxiHost(TaxiHost.NoDatabase);

        await DescribedFile.CompareAsync("api/realtime.v1.json", Describe(host));
    }

    [Fact]
    public async Task Every_event_names_the_hubs_that_it_goes_to()
    {
        await using var host = new TaxiHost(TaxiHost.NoDatabase);
        var described = JsonNode.Parse(Describe(host))!;

        Assert.Equal(
            ["""ChannelOpened 1 ["rider","driver","admin"]""", """ChannelTested 1 ["rider","driver","admin"]""",
                """DriverLocationUpdated 1 ["rider"]""", """DriverStateChanged 1 ["driver"]""",
                """NotificationCreated 1 ["rider","driver"]""", """OfferCreated 1 ["driver"]""", """OfferWithdrawn 1 ["driver"]""",
                """TripCodeRenewed 1 ["rider","driver"]""", """TripNeedsAttention 1 ["admin"]""", """TripStatusChanged 1 ["rider","driver"]"""],
            described["events"]!.AsArray().Select(known => $"{known!["type"]} {known["version"]} {known["hubs"]!.ToJsonString()}"));
        Assert.Equal("""{"rider":"/hubs/rider","driver":"/hubs/driver","admin":"/admin/hub"}""", described["hubs"]!.ToJsonString());
    }

    [Fact]
    public async Task An_event_of_a_later_plan_has_the_forms_of_the_other_description()
    {
        await using var host = new TaxiHost(TaxiHost.NoDatabase, builder =>
            builder.ConfigureServices(services => services.AddRealtimeEvent<ProbeForms>()));
        var described = JsonNode.Parse(Describe(host))!;
        var schemas = described["components"]!["schemas"]!;

        Assert.Equal(["ChannelOpened", "ChannelTested", "DriverLocationUpdated", "DriverStateChanged", "DriverWish", "GeoPoint", "LocalizedText", "NotificationCreated", "OfferCreated", "OfferResult", "OfferWithdrawn", "ProbeForms", "ProbeItem", "ProbeState", "RealtimeEnvelope", "TripAlertReason", "TripCodeRenewed", "TripNeedsAttention", "TripState", "TripStatusChanged"], schemas.AsObject().Select(schema => schema.Key));
        Assert.Equal("""{"enum":["First","Second"],"type":"string"}""", schemas["ProbeState"]!.ToJsonString());
        var probe = schemas["ProbeForms"]!;
        Assert.Equal("""["id","state","before","items","counts","note","at","share"]""", probe["required"]!.ToJsonString());
        var properties = probe["properties"]!.AsObject().ToDictionary(property => property.Key, property => property.Value!.ToJsonString());
        Assert.Equal("""{"type":"string","format":"uuid"}""", properties["id"]);
        Assert.Equal("""{"$ref":"#/components/schemas/ProbeState"}""", properties["state"]);
        Assert.Equal("""{"allOf":[{"$ref":"#/components/schemas/ProbeState"}],"nullable":true}""", properties["before"]);
        Assert.Equal("""{"type":"array","items":{"$ref":"#/components/schemas/ProbeItem"}}""", properties["items"]);
        Assert.Equal("""{"type":"object","additionalProperties":{"type":"integer","format":"int32"}}""", properties["counts"]);
        Assert.Equal("""{"type":"string","nullable":true}""", properties["note"]);
        Assert.Equal("""{"type":"string","format":"date-time","nullable":true}""", properties["at"]);
        Assert.Equal("""{"type":"number","format":"double"}""", properties["share"]);

        // What the server writes has exactly the described properties.
        var written = JsonSerializer.SerializeToElement(
            new ProbeForms(Guid.NewGuid(), ProbeState.First, null, [new(1)], new Dictionary<string, int>(), null, null, 0.5), JsonRules.Options);
        Assert.Equal(properties.Keys, written.EnumerateObject().Select(property => property.Name));
    }

    [Fact]
    public async Task A_form_that_the_description_does_not_know_fails()
    {
        await using var host = new TaxiHost(TaxiHost.NoDatabase, builder =>
            builder.ConfigureServices(services => services.AddRealtimeEvent<ProbeFare>()));

        var failure = Assert.Throws<InvalidOperationException>(() => Describe(host));

        Assert.StartsWith("Money has a form of its own.", failure.Message, StringComparison.Ordinal);
    }

    private static string Describe(TaxiHost host) => host.Services.GetRequiredService<RealtimeDescription>().Write();

    private enum ProbeState
    {
        First,
        Second,
    }

    private sealed record ProbeItem(int Number);

    private sealed record ProbeForms(
        Guid Id,
        ProbeState State,
        ProbeState? Before,
        IReadOnlyList<ProbeItem> Items,
        IReadOnlyDictionary<string, int> Counts,
        string? Note,
        DateTimeOffset? At,
        double Share) : IRealtimeEvent
    {
        public static RealtimeEventType EventType { get; } = new(ModuleNames.Messaging, nameof(ProbeForms), Version: 1, RealtimeHubs.Rider);
    }

    private sealed record ProbeFare(Money Fare) : IRealtimeEvent
    {
        public static RealtimeEventType EventType { get; } = new(ModuleNames.Messaging, nameof(ProbeFare), Version: 1, RealtimeHubs.Rider);
    }
}
