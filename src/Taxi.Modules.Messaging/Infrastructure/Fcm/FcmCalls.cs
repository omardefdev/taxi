using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;

namespace Taxi.Modules.Messaging.Infrastructure.Fcm;

/// <summary>What came back from one question.</summary>
/// <param name="Status">The HTTP status, or null when there was no answer.</param>
/// <param name="Body">What the documentation promises for a success, or null.</param>
/// <param name="Pause">The value of <c>Retry-After</c>, or null.</param>
/// <param name="Refusal">What a refusal says of itself, or null.</param>
internal readonly record struct FcmAnswer<T>(int? Status, T? Body, TimeSpan? Pause = null, FcmRefusal? Refusal = null)
    where T : class;

/// <summary>What the body of a refusal says.</summary>
/// <param name="Code">The <c>errorCode</c> of the detail <c>FcmError</c>, or null.</param>
/// <param name="NamesField">Whether there is a detail <c>BadRequest</c>: a field of the message is wrong.</param>
internal sealed record FcmRefusal(string? Code, bool NamesField);

/// <summary>The answer to the question for an access token. It is no record, because it holds the token.</summary>
internal sealed class FcmToken
{
    [JsonPropertyName("access_token")]
    public required string AccessToken { get; init; }

    /// <summary>In seconds.</summary>
    [JsonPropertyName("expires_in")]
    public required int ExpiresIn { get; init; }
}

/// <summary>The answer to a push that was taken.</summary>
internal sealed class FcmReceipt
{
    [JsonPropertyName("name")]
    public required string Name { get; init; }
}

/// <summary>
/// The two questions to the push service (PLAN-19 section 3.10), by the documentation of FCM of 2026-12-29. A question holds
/// a text for a person, a push token or a signed request, so it is in no line of the log and in no exception.
/// </summary>
internal sealed class FcmCalls(IHttpClientFactory clients, FcmAddresses addresses, TimeProvider clock)
{
    /// <summary>The name of the client, which logs nothing.</summary>
    public const string Client = "push";

    private const string TokenRequest = "urn:ietf:params:oauth:grant-type:jwt-bearer";

    /// <summary>The start of the type of a detail. The rest is its name.</summary>
    private const string TypePrefix = "type.googleapis.com/";

    public static void AddClient(IServiceCollection services) =>
        services.AddHttpClient(Client, client =>
            {
                // The caller has its own limit, on the clock of the server.
                client.Timeout = Timeout.InfiniteTimeSpan;
                client.MaxResponseContentBufferSize = 64 * 1024;
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                // No proxy of the computer and no other address gets a question.
                UseProxy = false,
                AllowAutoRedirect = false,
                UseCookies = false,
                // Nobody outside gets the number under which this server follows its own work.
                ActivityHeadersPropagator = null,
            })
            .RemoveAllLoggers();

    public Task<FcmAnswer<FcmToken>> AskForTokenAsync(string signedRequest, CancellationToken cancellationToken) => AskAsync<FcmToken>(
        new(HttpMethod.Post, new Uri(addresses.SignIn, "/token"))
        {
            Content = new FormUrlEncodedContent(
                new Dictionary<string, string> { ["grant_type"] = TokenRequest, ["assertion"] = signedRequest }),
        },
        token => token is { AccessToken.Length: > 0, ExpiresIn: > 0 },
        cancellationToken);

    public Task<FcmAnswer<FcmReceipt>> SendAsync(
        string project, string accessToken, IReadOnlyDictionary<string, object> message, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, new Uri(addresses.Service, $"/v1/projects/{project}/messages:send"))
        {
            // In one piece, so that the question says its length.
            Content = new ByteArrayContent(JsonSerializer.SerializeToUtf8Bytes(message, JsonSerializerOptions.Web)),
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json", "utf-8");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return AskAsync<FcmReceipt>(request, receipt => receipt.Name.Length > 0, cancellationToken);
    }

    private async Task<FcmAnswer<T>> AskAsync<T>(HttpRequestMessage request, Func<T, bool> isGood, CancellationToken cancellationToken)
        where T : class
    {
        using var question = request;
        using var client = clients.CreateClient(Client);
        try
        {
            using var response = await client.SendAsync(question, cancellationToken);
            var status = (int)response.StatusCode;
            var body = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            return response.StatusCode == HttpStatusCode.OK
                ? new(status, ReadBody(body, isGood))
                : new(status, null, PauseOf(response), ReadRefusal(body));
        }
        catch (Exception reason) when (reason is HttpRequestException or IOException)
        {
            return new(null, null);
        }
    }

    private static T? ReadBody<T>(byte[] body, Func<T, bool> isGood)
        where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(body) is { } read && isGood(read) ? read : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private TimeSpan? PauseOf(HttpResponseMessage response) => response.Headers.RetryAfter switch
    {
        { Delta: { } pause } => pause,
        { Date: { } moment } when moment > clock.GetUtcNow() => moment - clock.GetUtcNow(),
        _ => null,
    };

    /// <summary>Reads what a refusal says of itself. A body in another form says nothing.</summary>
    private static FcmRefusal? ReadRefusal(byte[] body)
    {
        try
        {
            using var read = JsonDocument.Parse(body);
            if (read.RootElement.ValueKind != JsonValueKind.Object
                || !read.RootElement.TryGetProperty("error", out var error) || error.ValueKind != JsonValueKind.Object
                || !error.TryGetProperty("details", out var details) || details.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            string? code = null;
            var namesField = false;
            foreach (var detail in details.EnumerateArray().Where(detail => detail.ValueKind == JsonValueKind.Object))
            {
                var type = detail.TryGetProperty("@type", out var name) && name.ValueKind == JsonValueKind.String ? name.GetString() : null;
                namesField |= type == TypePrefix + "google.rpc.BadRequest";
                if (type == TypePrefix + "google.firebase.fcm.v1.FcmError"
                    && detail.TryGetProperty("errorCode", out var value) && value.ValueKind == JsonValueKind.String)
                {
                    code = value.GetString();
                }
            }

            return new(code, namesField);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

/// <summary>
/// Where the push service is. In an environment both lead to the proxy, which alone has a way out. A value of the
/// configuration names the place and never the path.
/// </summary>
internal sealed record FcmAddresses(Uri SignIn, Uri Service)
{
    public const string SignInSetting = "Push:SignInAddress";

    public const string ServiceSetting = "Push:ServiceAddress";

    public const string GoogleSignIn = "https://oauth2.googleapis.com";

    public const string GoogleService = "https://fcm.googleapis.com";
}
