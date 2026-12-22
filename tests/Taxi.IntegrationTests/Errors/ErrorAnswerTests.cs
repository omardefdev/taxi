using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Npgsql;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Api;
using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;

namespace Taxi.IntegrationTests.Errors;

/// <summary>Every answer under <c>/api/v1</c> that is not a success, as an app receives it.</summary>
public sealed class ErrorAnswerTests : IAsyncDisposable
{
    private const string Inside = "Host=10.0.0.5 SELECT * FROM identity.riders";

    private readonly TaxiHost _host = new(TaxiHost.NoDatabase, builder => ProbeModule.AddTo(builder, Map));

    public static TheoryData<string, string> CodesAndLanguages =>
        [.. from error in ErrorCodes.Common from language in (string[])["ar", "en"] select (error.Code, language)];

    [Theory]
    [MemberData(nameof(CodesAndLanguages))]
    public async Task A_code_is_a_problem_document_in_the_language_of_the_request(string code, string language)
    {
        using var client = _host.CreateClient();
        var error = ErrorCodes.Common.Single(item => item.Code == code);

        var answer = await client.AskAsync("/api/v1/public/fail/" + code, ("Accept-Language", language));

        AssertProblem(answer, error);
        Assert.Equal("urn:taxi:error:" + code, answer.Member("type"));
        Assert.Equal(language == "ar" ? error.Title.Arabic : error.Title.English, answer.Member("title"));
        Assert.Equal(language == "ar" ? error.Detail.Arabic : error.Detail.English, answer.Member("detail"));
        Assert.Null(answer.Member("errors"));
    }

    [Theory]
    [InlineData("GET", "/api/v1", "common.not_found")]
    [InlineData("GET", "/api/v1/nothing/here", "common.not_found")]
    [InlineData("GET", "/API/V1/nothing/here", "common.not_found")]
    [InlineData("GET", "/api/v2/public/app-config", "common.not_found")]
    [InlineData("DELETE", "/api/v1/public/place", "common.method_not_allowed")]
    [InlineData("GET", "/api/v1/public/status/404", "common.not_found")]
    [InlineData("GET", "/api/v1/public/status/429", "common.rate_limited")]
    [InlineData("GET", "/api/v1/public/status/502", "common.unexpected_error")]
    [InlineData("GET", "/api/v1/public/too-large", "common.payload_too_large")]
    [InlineData("GET", "/api/v1/public/database", "common.temporarily_unavailable")]
    public async Task A_failure_that_no_module_wrote_is_a_problem_document_too(string method, string path, string code)
    {
        using var client = _host.CreateClient();

        var answer = await client.SendAsync(new HttpMethod(method), path, null);

        AssertProblem(answer, ErrorCodes.Common.Single(item => item.Code == code));
    }

    [Theory]
    [InlineData("""{"lat":"north","lng":36.2}""", "pickup: malformed")]
    [InlineData("""{"lat":91,"lng":36.2}""", "pickup: malformed")]
    [InlineData("""{"lng":36.2}""", "pickup: malformed")]
    [InlineData("7", "pickup: malformed")]
    public async Task A_wrong_value_in_the_body_names_its_field(string pickup, string expected)
    {
        using var client = _host.CreateClient();

        var answer = await client.SendAsync(HttpMethod.Post, "/api/v1/public/place", Json($$"""{"pickup":{{pickup}}}"""));

        AssertProblem(answer, CommonErrors.ValidationFailed);
        Assert.Equal([expected], answer.FieldErrors());
    }

    [Theory]
    [InlineData("{", "body: malformed")]
    [InlineData("[1]", "body: malformed")]
    public async Task A_body_that_cannot_be_read_is_a_validation_error(string body, string expected)
    {
        using var client = _host.CreateClient();

        var answer = await client.SendAsync(HttpMethod.Post, "/api/v1/public/place", Json(body));

        AssertProblem(answer, CommonErrors.ValidationFailed);
        Assert.Equal([expected], answer.FieldErrors());
    }

    [Fact]
    public async Task A_body_of_another_type_is_refused()
    {
        using var client = _host.CreateClient();
        using var content = new StringContent("pickup=1", MediaTypeHeaderValue.Parse("application/x-www-form-urlencoded"));

        var answer = await client.SendAsync(HttpMethod.Post, "/api/v1/public/place", content);

        AssertProblem(answer, CommonErrors.UnsupportedMediaType);
    }

    [Fact]
    public async Task The_errors_of_the_fields_come_together_in_the_language_of_the_request()
    {
        using var client = _host.CreateClient();

        var answer = await client.AskAsync("/api/v1/public/validation", ("Accept-Language", "en"));

        AssertProblem(answer, CommonErrors.ValidationFailed);
        Assert.Equal(
            """{"name":[{"code":"required","message":"This field is required."}],"seconds":[{"code":"out_of_range","message":"The value must be 5 to 60."}]}""",
            answer.Member("errors"));
    }

    [Theory]
    [InlineData("ar")]
    [InlineData("en")]
    public async Task A_failure_that_nobody_expected_shows_nothing_of_the_inside(string language)
    {
        using var client = _host.CreateClient();

        var answer = await client.AskAsync("/api/v1/public/crash", ("Accept-Language", language));

        AssertProblem(answer, CommonErrors.UnexpectedError);
        Assert.All(
            ["10.0.0.5", "SELECT", "identity", "Exception", " at ", "Taxi."],
            part => Assert.DoesNotContain(part, answer.Text, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Every_request_has_a_trace_of_its_own()
    {
        using var client = _host.CreateClient();

        var first = await client.AskAsync("/api/v1/nothing");
        var second = await client.AskAsync("/api/v1/nothing");

        Assert.NotEqual(first.Member("traceId"), second.Member("traceId"));
    }

    [Fact]
    public async Task A_path_outside_the_interface_keeps_its_plain_answer()
    {
        using var client = _host.CreateClient();

        var answer = await client.AskAsync("/nothing");

        Assert.Equal(HttpStatusCode.NotFound, answer.Status);
        Assert.Equal("", answer.Text);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private static void AssertProblem(Answer answer, ErrorCode error)
    {
        Assert.Equal(error.Status, (int)answer.Status);
        Assert.Equal("application/problem+json", answer.MediaType?.MediaType);
        Assert.Equal(error.Code, answer.Member("code"));
        Assert.Equal(error.Status, answer.Json.GetProperty("status").GetInt32());
        Assert.Matches("^[0-9a-f]{32}$", answer.Member("traceId"));
    }

    private static StringContent Json(string body) => new(body, Encoding.UTF8, "application/json");

    private static void Map(IEndpointRouteBuilder endpoints)
    {
        var api = endpoints.MapApi();
        api.MapGet("/public/fail/{code}", IResult (string code) =>
            throw new AppException(ErrorCodes.Common.Single(error => error.Code == code)));
        api.MapGet("/public/crash", IResult () =>
            throw new InvalidOperationException(Inside, new ArgumentException(Inside)));
        api.MapGet("/public/status/{status:int}", (int status) => TypedResults.StatusCode(status));
        api.MapGet("/public/too-large", IResult () =>
            throw new BadHttpRequestException(Inside, StatusCodes.Status413PayloadTooLarge));
        api.MapGet("/public/validation", IResult () =>
        {
            new Validation()
                .Require(false, "seconds", FieldError.OutOfRange(5, 60))
                .Require(false, "name", FieldError.Required)
                .Require(true, "phone", FieldError.Required)
                .ThrowIfAny();
            return TypedResults.Ok();
        });
        api.MapGet("/public/database", async (NpgsqlDataSource database) =>
        {
            await using var connection = await database.OpenConnectionAsync();
        });
        api.MapPost("/public/place", (PlaceRequest request) => TypedResults.Ok(request));
    }

    private sealed record PlaceRequest(GeoPoint? Pickup);
}
