using System.Buffers.Text;
using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Taxi.IntegrationTests.Catalog;

namespace Taxi.IntegrationTests.Messaging;

/// <summary>One question for an access token: the form, and the signed request in its two parts.</summary>
internal sealed record TokenQuestion(IReadOnlyList<string> Fields, JsonElement Head, JsonElement Claims);

/// <summary>One push as it arrived.</summary>
internal sealed record ArrivedPush(string Path, string? AccessToken, string? MediaType, JsonElement Message);

/// <summary>
/// Plays both services of Google on one free port of this computer, by the documentation of FCM. It gives an access token
/// for a request alone that the right key signed. The key and its project are invented, and made when the test runs.
/// </summary>
internal sealed class PlayedFcm : IAsyncDisposable
{
    public const string Project = "played-project-17";

    public const string KeyId = "played-key-number-one";

    public const string Email = "sender@played-project-17.example.test";

    private readonly ConcurrentQueue<TokenQuestion> _tokens = new();
    private readonly ConcurrentQueue<ArrivedPush> _pushes = new();
    private readonly ConcurrentQueue<(string Path, IReadOnlyList<string> Headers)> _asked = new();
    private readonly SemaphoreSlim _arrived = new(0);
    private readonly RSA _key = RSA.Create(2048);
    private readonly WebApplication _app;

    private PlayedFcm()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        _app = builder.Build();
        _app.Run(AnswerAsync);
    }

    public string Address { get; private set; } = "";

    /// <summary>The text of the file with the key, as a person downloads it.</summary>
    public string KeyFile => KeyFileOf(_key.ExportPkcs8PrivateKeyPem());

    /// <summary>Every question for an access token.</summary>
    public IReadOnlyList<TokenQuestion> Tokens => [.. _tokens];

    public IReadOnlyList<ArrivedPush> Pushes => [.. _pushes];

    /// <summary>Every question, also one that nobody documented, with the names of its headers.</summary>
    public IReadOnlyList<(string Path, IReadOnlyList<string> Headers)> Asked => [.. _asked];

    /// <summary>The seconds that an access token lives.</summary>
    public int Life { get; set; } = 3599;

    /// <summary>What a question for an access token gets in place of one, or null.</summary>
    public RequestDelegate? NoToken { get; set; }

    /// <summary>What the next pushes get.</summary>
    public RequestDelegate Reply { get; set; } = Taken;

    /// <summary>The success of the documentation.</summary>
    public static RequestDelegate Taken { get; } =
        PlayedMapService.Body(HttpStatusCode.OK, $$"""{"name":"projects/{{Project}}/messages/0:1500415314455276%31bd1c9631bd1c96"}""");

    public static async Task<PlayedFcm> StartAsync()
    {
        var service = new PlayedFcm();
        await service._app.StartAsync(TestContext.Current.CancellationToken);
        service.Address = service._app.Urls.Single();
        return service;
    }

    /// <summary>Gives a server the key and both addresses.</summary>
    public void AddTo(IWebHostBuilder builder)
    {
        builder.UseSetting("Push:ServiceAccount", KeyFile);
        builder.UseSetting("Push:SignInAddress", Address);
        builder.UseSetting("Push:ServiceAddress", Address);
    }

    public static string KeyFileOf(string pem, string type = "service_account", string project = Project) => JsonSerializer.Serialize(
        new Dictionary<string, string>
        {
            ["type"] = type,
            ["project_id"] = project,
            ["private_key_id"] = KeyId,
            ["private_key"] = pem,
            ["client_email"] = Email,
            ["client_id"] = "100000000000000000017",
            ["token_uri"] = "https://elsewhere.example.test/token",
        });

    /// <summary>A refusal in the form of the documentation.</summary>
    public static RequestDelegate Refuse(
        int status, string word, string? code = null, bool namesField = false, params (string Name, string Value)[] headers)
    {
        var details = new List<object>();
        if (code is not null)
        {
            details.Add(new Dictionary<string, string> { ["@type"] = "type.googleapis.com/google.firebase.fcm.v1.FcmError", ["errorCode"] = code });
        }

        if (namesField)
        {
            details.Add(new Dictionary<string, object>
            {
                ["@type"] = "type.googleapis.com/google.rpc.BadRequest",
                ["fieldViolations"] = new[] { new { field = "message.android.ttl", description = "Invalid value" } },
            });
        }

        var body = JsonSerializer.Serialize(new { error = new { code = status, message = "A played refusal", status = word, details } });
        return context =>
        {
            foreach (var (name, value) in headers)
            {
                context.Response.Headers[name] = value;
            }

            return PlayedMapService.Body((HttpStatusCode)status, body)(context);
        };
    }

    /// <summary>Waits until one more push is here.</summary>
    public async Task WaitForPushAsync() =>
        Assert.True(await _arrived.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken), "No push arrived.");

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        _arrived.Dispose();
        _key.Dispose();
    }

    private Task AnswerAsync(HttpContext context)
    {
        _asked.Enqueue((context.Request.Path, [.. context.Request.Headers.Keys.Order(StringComparer.Ordinal)]));
        return (context.Request.Method, context.Request.Path.Value, context.Request.QueryString.HasValue) switch
        {
            ("POST", "/token", false) => GiveTokenAsync(context),
            ("POST", $"/v1/projects/{Project}/messages:send", false) => TakePushAsync(context),
            _ => PlayedMapService.Status(HttpStatusCode.NotFound)(context),
        };
    }

    private async Task GiveTokenAsync(HttpContext context)
    {
        var form = await context.Request.ReadFormAsync();
        var parts = form["assertion"].ToString().Split('.');
        if (parts.Length != 3
            || form["grant_type"] != "urn:ietf:params:oauth:grant-type:jwt-bearer"
            || !_key.VerifyData(
                Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}"), Base64Url.DecodeFromChars(parts[2]), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
        {
            await Refused(context);
            return;
        }

        _tokens.Enqueue(new([.. form.Keys.Order(StringComparer.Ordinal)], Read(parts[0]), Read(parts[1])));
        await (NoToken ?? PlayedMapService.Body(
            HttpStatusCode.OK,
            JsonSerializer.Serialize(new { access_token = $"access-{_tokens.Count}", expires_in = Life, token_type = "Bearer" })))(context);

        static JsonElement Read(string part) => JsonDocument.Parse(Base64Url.DecodeFromChars(part)).RootElement;
    }

    private static Task Refused(HttpContext context) => PlayedMapService.Body(
        HttpStatusCode.BadRequest, """{"error":"invalid_grant","error_description":"Invalid JWT Signature."}""")(context);

    private async Task TakePushAsync(HttpContext context)
    {
        var body = await JsonDocument.ParseAsync(context.Request.Body);
        var authorization = context.Request.Headers.Authorization.ToString();
        _pushes.Enqueue(new(
            context.Request.Path, authorization.StartsWith("Bearer ", StringComparison.Ordinal) ? authorization["Bearer ".Length..] : null,
            context.Request.ContentType, body.RootElement));
        _arrived.Release();
        await Reply(context);
    }
}
