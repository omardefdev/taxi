using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Api;
using Taxi.Shared.Primitives;

namespace Taxi.IntegrationTests.OpenApi;

/// <summary>The description of the interface, and its copy in the repository.</summary>
public sealed class DescriptionTests(PostgresServer server)
{
    private const string FileName = "api/openapi.v1.json";

    [Fact]
    public async Task The_file_in_the_repository_is_what_the_server_describes()
    {
        await using var host = new TaxiHost(TaxiHost.NoDatabase);
        await DescribedFile.CompareAsync(FileName, await DescribeAsync(host));
    }

    [Fact]
    public async Task The_description_holds_the_errors_the_headers_and_the_settings_of_the_app()
    {
        await using var host = new TaxiHost(TaxiHost.NoDatabase);
        var document = JsonDocument.Parse(await DescribeAsync(host)).RootElement;

        var operation = document.GetProperty("paths").GetProperty("/api/v1/public/app-config").GetProperty("get");
        Assert.Equal("GetAppConfig", operation.GetProperty("operationId").GetString());
        Assert.Equal(["Accept-Language", "X-App*", "X-App-Version*", "X-App-Platform*"], Headers(operation));
        Assert.Equal(
            "#/components/schemas/ProblemDocument",
            operation.GetProperty("responses").GetProperty("default").GetProperty("content")
                .GetProperty("application/problem+json").GetProperty("schema").GetProperty("$ref").GetString());
        Assert.Equal(
            ["code", "detail", "status", "title", "traceId", "type"],
            document.GetProperty("components").GetProperty("schemas").GetProperty("ProblemDocument").GetProperty("required")
                .EnumerateArray().Select(name => name.GetString()).Order(StringComparer.Ordinal));
        Assert.False(document.TryGetProperty("servers", out _));
    }

    [Fact]
    public async Task An_endpoint_of_a_later_plan_gets_its_headers_and_the_primitives_their_form()
    {
        await using var host = new TaxiHost(TaxiHost.NoDatabase, builder => ProbeModule.AddTo(builder, endpoints =>
        {
            endpoints.MapApi().MapGet("/rider/probe", () => TypedResults.Ok(new Probe(new(1, "SYP"), new(0, 0), default, null)));
            endpoints.MapApi().MapGet("/public/probe", () => TypedResults.Ok());
        }));
        var document = JsonDocument.Parse(await DescribeAsync(host)).RootElement;
        var paths = document.GetProperty("paths");
        var schemas = document.GetProperty("components").GetProperty("schemas");

        Assert.Equal(
            ["Accept-Language", "X-App*", "X-App-Version*", "X-App-Platform*"], Headers(paths.GetProperty("/api/v1/rider/probe").GetProperty("get")));
        Assert.Equal(["Accept-Language"], Headers(paths.GetProperty("/api/v1/public/probe").GetProperty("get")));
        Assert.Equal("string", schemas.GetProperty("Money").GetProperty("properties").GetProperty("amount").GetProperty("type").GetString());
        Assert.Equal("number", schemas.GetProperty("GeoPoint").GetProperty("properties").GetProperty("lat").GetProperty("type").GetString());
        var probe = schemas.GetProperty("Probe").GetProperty("properties");
        Assert.Equal("""{"type":"string","format":"date-time"}""", Compact(probe.GetProperty("startedAt")));
        Assert.Equal("""{"type":"string","format":"date-time","nullable":true}""", Compact(probe.GetProperty("endedAt")));
    }

    [Fact]
    public async Task The_paths_say_which_of_them_need_a_session_and_how_it_is_sent()
    {
        await using var host = new TaxiHost(TaxiHost.NoDatabase);
        var document = JsonDocument.Parse(await DescribeAsync(host)).RootElement;

        var withSession =
            from path in document.GetProperty("paths").EnumerateObject()
            from operation in path.Value.EnumerateObject()
            where operation.Value.TryGetProperty("security", out var security)
                && security.EnumerateArray().Single().TryGetProperty("session", out _)
            select $"{operation.Name} {path.Name["/api/v1".Length..]}";

        Assert.Equal(
            [
                "delete /devices/current/push-token", "delete /rider/saved-addresses/{id}",
                "get /driver/notifications", "get /driver/offers/current", "get /driver/profile", "get /driver/state", "get /maps/reverse", "get /maps/route", "get /maps/search", "get /rider/consents", "get /rider/notifications", "get /rider/profile", "get /rider/saved-addresses", "get /trips", "get /trips/current", "get /trips/{id}", "get /trips/{id}/invoice",
                "patch /driver/profile", "patch /rider/profile", "patch /rider/saved-addresses/{id}",
                "post /auth/sign-out", "post /catalog/estimates", "post /driver/locations", "post /driver/notifications/read", "post /driver/offers/{id}/accept", "post /driver/offers/{id}/reject", "post /driver/offline", "post /driver/online", "post /rider/account/deletion", "post /rider/account/deletion/code", "post /rider/consents", "post /rider/notifications/read", "post /rider/registration", "post /rider/saved-addresses", "post /trips",
                "post /trips/{id}/arrive", "post /trips/{id}/cancel", "post /trips/{id}/cash-payment", "post /trips/{id}/end", "post /trips/{id}/no-show", "post /trips/{id}/rating",
                "post /trips/{id}/start",
                "put /devices/current/push-token",
            ],
            withSession.Order(StringComparer.Ordinal));
        var scheme = document.GetProperty("components").GetProperty("securitySchemes").GetProperty("session");
        Assert.Equal(("http", "bearer"), (scheme.GetProperty("type").GetString(), scheme.GetProperty("scheme").GetString()));
    }

    [Fact]
    public async Task An_enumeration_is_a_text_and_can_be_left_out_of_a_change()
    {
        await using var host = new TaxiHost(TaxiHost.NoDatabase);
        var schemas = JsonDocument.Parse(await DescribeAsync(host)).RootElement.GetProperty("components").GetProperty("schemas");

        var language = schemas.GetProperty("Language");
        Assert.Equal("string", language.GetProperty("type").GetString());
        Assert.Equal(["ar", "en"], language.GetProperty("enum").EnumerateArray().Select(value => value.GetString()));
        var change = schemas.GetProperty("ChangeRiderProfileBody").GetProperty("properties").GetProperty("language");
        Assert.True(change.GetProperty("nullable").GetBoolean());
        Assert.Equal(
            "#/components/schemas/Language", change.GetProperty("allOf").EnumerateArray().Single().GetProperty("$ref").GetString());
    }

    [Theory]
    [InlineData("Development", 200)]
    [InlineData("Staging", 404)]
    [InlineData("Production", 404)]
    public async Task The_server_shows_the_description_only_in_development(string environment, int status)
    {
        var connection = await server.CreateDatabaseAsync();
        await using var host = new TaxiHost(connection, builder =>
        {
            builder.RunIn(environment);
            SilentSmsProvider.AddTo(builder);
        });
        using var client = host.CreateClient();

        var answer = await client.AskAsync("/openapi/v1.json");

        Assert.Equal(status, (int)answer.Status);
        if (status == StatusCodes.Status200OK)
        {
            Assert.Equal(await DescribeAsync(host), answer.Text.ReplaceLineEndings("\n") + "\n");
        }
    }

    private static string Compact(JsonElement schema) => JsonSerializer.Serialize(schema);

    private static IEnumerable<string> Headers(JsonElement operation) =>
        from parameter in operation.GetProperty("parameters").EnumerateArray()
        let required = parameter.TryGetProperty("required", out var value) && value.GetBoolean()
        where parameter.GetProperty("in").GetString() == "header"
        select parameter.GetProperty("name").GetString() + (required ? "*" : "");

    private static async Task<string> DescribeAsync(TaxiHost host)
    {
        var provider = host.Services.GetRequiredKeyedService<IOpenApiDocumentProvider>("v1");
        var document = await provider.GetOpenApiDocumentAsync(TestContext.Current.CancellationToken);
        var text = await document.SerializeAsJsonAsync(OpenApiSpecVersion.OpenApi3_0, TestContext.Current.CancellationToken);
        return text.ReplaceLineEndings("\n") + "\n";
    }

    private sealed record Probe(Money Fare, GeoPoint Pickup, DateTimeOffset StartedAt, DateTimeOffset? EndedAt);
}
