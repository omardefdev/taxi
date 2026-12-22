using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Api;
using Taxi.Shared.Requests;

namespace Taxi.IntegrationTests.Requests;

public sealed class RequestContextTests : IAsyncDisposable
{
    private readonly TaxiHost _host = new(TaxiHost.NoDatabase, builder =>
    {
        ProbeModule.AddTo(builder, Map);
        DefaultSettings.AddTo(builder);
    });

    [Theory]
    [InlineData(null, "ar")]
    [InlineData("", "ar")]
    [InlineData("ar", "ar")]
    [InlineData("ar-SY", "ar")]
    [InlineData("en", "en")]
    [InlineData("EN-us", "en")]
    [InlineData("fr", "ar")]
    [InlineData("fr, en;q=0.5", "en")]
    [InlineData("ar;q=0.4, en;q=0.9", "en")]
    [InlineData("en;q=0", "ar")]
    [InlineData("eng", "ar")]
    [InlineData("%%%", "ar")]
    public async Task The_language_is_the_preferred_one_that_the_system_has_and_else_arabic(string? header, string expected)
    {
        using var client = _host.CreateClient();

        var answer = await client.AskAsync("/api/v1/public/context", header is null ? [] : [("Accept-Language", header)]);

        Assert.Equal(expected, answer.Member("language"));
    }

    [Fact]
    public async Task An_app_path_receives_the_app_of_the_request()
    {
        using var client = _host.CreateClient();

        var answer = await client.AskAsync(
            "/api/v1/auth/context", ("X-App", "driver"), ("X-App-Version", "1.12.3"), ("X-App-Platform", "ios"));

        Assert.Equal("Driver 1.12.3 Ios", answer.Member("app"));
    }

    [Theory]
    [InlineData(null, null, null, "X-App: required, X-App-Platform: required, X-App-Version: required")]
    [InlineData("Rider", "1.0.0", "android", "X-App: unknown_value")]
    [InlineData("rider", "1.0", "android", "X-App-Version: malformed")]
    [InlineData("rider", "1.0.0+7", "android", "X-App-Version: malformed")]
    [InlineData("rider", "١.٠.٠", "android", "X-App-Version: malformed")]
    [InlineData("admin", "x", "windows", "X-App: unknown_value, X-App-Platform: unknown_value, X-App-Version: malformed")]
    public async Task An_app_path_needs_the_three_headers_and_names_each_wrong_one(
        string? app, string? version, string? platform, string expected)
    {
        using var client = _host.CreateClient();
        var headers = new (string Name, string? Value)[] { ("X-App", app), ("X-App-Version", version), ("X-App-Platform", platform) }
            .Where(header => header.Value is not null)
            .Select(header => (header.Name, header.Value!))
            .ToArray();

        var answer = await client.AskAsync("/api/v1/auth/context", headers);

        Assert.Equal(StatusCodes.Status400BadRequest, (int)answer.Status);
        Assert.Equal("common.validation_failed", answer.Member("code"));
        Assert.Equal(expected, string.Join(", ", answer.FieldErrors()));
    }

    [Theory]
    [InlineData("/api/v1/public/context")]
    [InlineData("/API/v1/Public/context")]
    [InlineData("/api/v1/webhooks/context")]
    public async Task The_public_and_an_outside_provider_need_no_header(string path)
    {
        using var client = _host.CreateClient();

        var answer = await client.AskAsync(path);

        Assert.Equal(StatusCodes.Status200OK, (int)answer.Status);
        Assert.Equal("", answer.Member("app"));
    }

    [Fact]
    public async Task A_name_that_only_begins_like_public_is_an_app_path()
    {
        using var client = _host.CreateClient();

        var answer = await client.AskAsync("/api/v1/publications");

        Assert.Equal(StatusCodes.Status400BadRequest, (int)answer.Status);
    }

    [Fact]
    public async Task Without_a_request_the_system_acts_and_without_a_staff_member_a_request_has_no_actor()
    {
        await using var scope = _host.Services.CreateAsyncScope();
        var nobody = scope.ServiceProvider.GetRequiredService<IRequestContext>();
        using var client = _host.CreateClient();

        Assert.True(nobody.Actor.IsSystem);
        Assert.Null(nobody.NetworkAddress);
        Assert.Equal("none", (await client.AskAsync("/api/v1/public/actor")).Member("actor"));
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private static void Map(IEndpointRouteBuilder endpoints)
    {
        var api = endpoints.MapApi();
        foreach (var path in (string[])["/public/context", "/webhooks/context", "/auth/context", "/publications"])
        {
            api.MapGet(path, (IRequestContext request) => TypedResults.Ok(new
            {
                request.Language,
                App = request.App is { } app ? $"{app.App} {app.Version} {app.Platform}" : "",
            }));
        }

        api.MapGet("/public/actor", (IRequestContext request) => TypedResults.Ok(new { Actor = NameOf(request) }));
    }

    private static string NameOf(IRequestContext request)
    {
        try
        {
            return request.Actor.UserName ?? "system";
        }
        catch (InvalidOperationException)
        {
            return "none";
        }
    }
}
