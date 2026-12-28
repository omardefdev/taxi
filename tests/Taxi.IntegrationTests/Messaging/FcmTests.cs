using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Messaging.Application.Pushes;
using Taxi.Modules.Messaging.Infrastructure;
using Taxi.Modules.Messaging.Infrastructure.Fcm;
using Taxi.Shared.Identity;
using Taxi.Shared.Requests;

namespace Taxi.IntegrationTests.Messaging;

/// <summary>
/// AC-19-n: the client of FCM against a service that this test plays by the documentation of 2026-12-29. It proves that we do
/// what the documentation says, and not what Google does.
/// </summary>
public sealed class FcmTests(PostgresServer server) : IAsyncLifetime
{
    private const string Text = "نص يخص ليلى وحدها";
    private const string Phone = "played-installation-0001";

    private static readonly Guid Trip = Guid.Parse("0198b7a4-0000-7000-8000-000000000001");
    private static readonly Guid Offer = Guid.Parse("0198b7a4-0000-7000-8000-000000000002");

    private readonly TestClock _clock = new() { MovesPauses = true };
    private readonly CapturedLog _log = new();
    private PlayedFcm _fcm = null!;
    private TaxiHost _host = null!;
    private IPushService _service = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _fcm = await PlayedFcm.StartAsync();
        _host = new(TaxiHost.NoDatabase, builder =>
        {
            _fcm.AddTo(builder);
            _log.AddTo(builder);
            builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(_clock));
        });
        _service = _host.Services.GetRequiredService<IPushService>();
    }

    public async ValueTask DisposeAsync()
    {
        await _host.DisposeAsync();
        await _fcm.DisposeAsync();
    }

    // The access token

    [Fact]
    public async Task The_request_for_an_access_token_is_signed_and_has_the_documented_claims()
    {
        Assert.Equal(new PushAnswer(PushResult.Taken), await PushAsync());

        // The played service checked the signature before it kept the question.
        var question = Assert.Single(_fcm.Tokens);
        Assert.Equal(["assertion", "grant_type"], question.Fields);
        AssertJson("""{"alg":"RS256","typ":"JWT","kid":"played-key-number-one"}""", question.Head);
        var now = _clock.GetUtcNow().ToUnixTimeSeconds();
        AssertJson(
            $$"""
            {
              "iss": "sender@played-project-17.example.test", "scope": "https://www.googleapis.com/auth/firebase.messaging",
              "aud": "https://oauth2.googleapis.com/token", "iat": {{now}}, "exp": {{now + 3600}}
            }
            """,
            question.Claims);
    }

    [Fact]
    public async Task One_access_token_serves_until_five_minutes_before_its_end()
    {
        await Task.WhenAll(Enumerable.Range(0, 30).Select(_ => PushAsync()));
        _clock.Advance(TimeSpan.FromSeconds(3599 - 301));
        await PushAsync();
        Assert.Single(_fcm.Tokens);

        _clock.Advance(TimeSpan.FromSeconds(1));
        await PushAsync();

        Assert.Equal(2, _fcm.Tokens.Count);
        Assert.Equal([.. Enumerable.Repeat("access-1", 31), "access-2"], _fcm.Pushes.Select(push => push.AccessToken));
    }

    [Fact]
    public async Task An_access_token_that_is_refused_is_asked_for_once_more_and_once_only()
    {
        await PushAsync();
        _fcm.Reply = context => context.Request.Headers.Authorization == "Bearer access-1"
            ? PlayedFcm.Refuse(401, "UNAUTHENTICATED")(context)
            : PlayedFcm.Taken(context);
        Assert.Equal(PushResult.Taken, (await PushAsync()).Result);
        Assert.Equal((2, 3), (_fcm.Tokens.Count, _fcm.Pushes.Count));

        _fcm.Reply = PlayedFcm.Refuse(401, "UNAUTHENTICATED");
        Assert.Equal(PushResult.Refused, (await PushAsync()).Result);
        Assert.Equal((3, 5), (_fcm.Tokens.Count, _fcm.Pushes.Count));
        AssertLogged("Error", "The push service refuses the Key of a push (null), status 401. This push is not tried again");
    }

    [Theory]
    [InlineData(400, null, nameof(PushResult.Refused))]
    [InlineData(401, null, nameof(PushResult.Refused))]
    [InlineData(429, null, nameof(PushResult.Busy))]
    [InlineData(500, null, nameof(PushResult.Busy))]
    [InlineData(503, "20", nameof(PushResult.Busy))]
    [InlineData(200, null, nameof(PushResult.Busy))]
    public async Task Without_an_access_token_no_push_is_sent(int status, string? pause, string result)
    {
        // With 200 the body is none that the documentation knows.
        _fcm.NoToken = context =>
        {
            if (pause is not null)
            {
                context.Response.Headers.RetryAfter = pause;
            }

            return PlayedMapService.Body((HttpStatusCode)status, """{"error":"played"}""")(context);
        };

        var answer = await PushAsync();

        Assert.Equal(result, answer.Result.ToString());
        Assert.Equal(status switch { 429 => 60, 503 => 20, _ => null }, answer.Pause?.TotalSeconds);
        Assert.Empty(_fcm.Pushes);
    }

    // The push

    [Fact]
    public async Task A_push_has_the_documented_fields_and_nothing_beside_them()
    {
        var id = Guid.CreateVersion7(_clock.GetUtcNow());

        await PushAsync(Push("ntf.driver_arrived_rider", TimeSpan.FromMinutes(59.99), id, trip: Trip));
        await PushAsync(Push("ntf.offer_new_driver", TimeSpan.FromSeconds(10), id, offer: Offer));
        await PushAsync(Push("ntf.driver_offline_driver", TimeSpan.FromHours(1), id));

        var deadline = _clock.GetUtcNow().AddSeconds(10).UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", System.Globalization.CultureInfo.InvariantCulture);
        AssertMessage(0, $$"""{"notificationId":"{{id}}","kind":"ntf.driver_arrived_rider","tripId":"{{Trip}}"}""", "3599s", "messages", $"trip-{Trip}");
        AssertMessage(1, $$"""{"notificationId":"{{id}}","kind":"ntf.offer_new_driver","offerId":"{{Offer}}","deadline":"{{deadline}}"}""", "10s", "offers", $"offer-{Offer}");
        AssertMessage(2, $$"""{"notificationId":"{{id}}","kind":"ntf.driver_offline_driver"}""", "3600s", "messages", "ntf.driver_offline_driver");
        Assert.All(_fcm.Pushes, push =>
        {
            Assert.Equal(("/v1/projects/played-project-17/messages:send", "access-1"), (push.Path, push.AccessToken));
            Assert.StartsWith("application/json", push.MediaType, StringComparison.Ordinal);
            // The documentation allows 4,096 bytes.
            Assert.InRange(push.Message.GetRawText().Length, 1, 2_000);
        });
    }

    /// <summary>Every answer of the documentation, and what it means for a phone (PLAN-19 section 3.8).</summary>
    [Theory]
    [InlineData(404, "NOT_FOUND", "UNREGISTERED", false, null, nameof(PushResult.Gone), null)]
    [InlineData(403, "PERMISSION_DENIED", "SENDER_ID_MISMATCH", false, null, nameof(PushResult.Gone), null)]
    [InlineData(400, "INVALID_ARGUMENT", "INVALID_ARGUMENT", false, null, nameof(PushResult.Gone), null)]
    [InlineData(400, "INVALID_ARGUMENT", "INVALID_ARGUMENT", true, null, nameof(PushResult.Refused), null)]
    [InlineData(400, "INVALID_ARGUMENT", null, true, null, nameof(PushResult.Refused), null)]
    [InlineData(400, "INVALID_ARGUMENT", null, false, null, nameof(PushResult.Refused), null)]
    [InlineData(404, "NOT_FOUND", null, false, null, nameof(PushResult.Refused), null)]
    [InlineData(403, "PERMISSION_DENIED", null, false, null, nameof(PushResult.Refused), null)]
    [InlineData(401, "UNAUTHENTICATED", "THIRD_PARTY_AUTH_ERROR", false, null, nameof(PushResult.Refused), null)]
    [InlineData(429, "RESOURCE_EXHAUSTED", "QUOTA_EXCEEDED", false, null, nameof(PushResult.Busy), 60)]
    [InlineData(429, "RESOURCE_EXHAUSTED", "QUOTA_EXCEEDED", false, "7", nameof(PushResult.Busy), 7)]
    [InlineData(503, "UNAVAILABLE", "UNAVAILABLE", false, "30", nameof(PushResult.Busy), 30)]
    [InlineData(503, "UNAVAILABLE", "UNAVAILABLE", false, "Mon, 01 Mar 2027 21:00:30 GMT", nameof(PushResult.Busy), 59)]
    [InlineData(503, "UNAVAILABLE", "UNAVAILABLE", false, null, nameof(PushResult.Busy), null)]
    [InlineData(500, "INTERNAL", "INTERNAL", false, null, nameof(PushResult.Busy), null)]
    [InlineData(302, "FOUND", null, false, null, nameof(PushResult.Refused), null)]
    public async Task Each_answer_of_the_service_has_its_meaning(
        int status, string word, string? code, bool namesField, string? retryAfter, string result, int? pause)
    {
        _fcm.Reply = PlayedFcm.Refuse(
            status, word, code, namesField,
            [.. retryAfter is null ? [] : new[] { ("Retry-After", retryAfter) }, .. status == 302 ? new[] { ("Location", _fcm.Address + "/token") } : []]);

        var answer = await PushAsync();

        Assert.Equal((result, pause), (answer.Result.ToString(), answer.Pause is { } named ? (int?)Math.Round(named.TotalSeconds) : null));
        // An address that an answer names gets no question.
        Assert.Equal(["/token", $"/v1/projects/{PlayedFcm.Project}/messages:send"], _fcm.Asked.Select(asked => asked.Path));
        Assert.Equal(
            result == nameof(PushResult.Refused) ? 1 : 0,
            Lines("The push service refuses the").Count(line => line.StartsWith("Error", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("""{"error":"text"}""", 503)]
    [InlineData("""{"error":{"details":[1,{"@type":7},{"@type":"type.googleapis.com/google.firebase.fcm.v1.FcmError","errorCode":3}]}}""", 503)]
    [InlineData("not json", 500)]
    [InlineData("[]", 200)]
    [InlineData("{}", 200)]
    public async Task An_answer_in_another_form_is_a_failure_of_the_service(string body, int status)
    {
        _fcm.Reply = PlayedMapService.Body((HttpStatusCode)status, body);

        Assert.Equal(PushResult.Busy, (await PushAsync()).Result);

        AssertLogged("Warning", $"The push service failed, status {status}. Failures in a row: 1");
    }

    /// <summary>The proxy of the test lets every question go its own way, so it changes nothing for the tests beside this one.</summary>
    [Fact]
    public async Task A_question_asks_no_proxy_of_the_computer_and_says_nothing_of_the_work_of_the_server()
    {
        var proxy = new ListeningProxy();
        var before = HttpClient.DefaultProxy;
        HttpClient.DefaultProxy = proxy;
        try
        {
            using var work = new Activity("a round of the notifications").Start();
            Assert.Equal(PushResult.Taken, (await PushAsync()).Result);
        }
        finally
        {
            HttpClient.DefaultProxy = before;
        }

        Assert.DoesNotContain(new Uri(_fcm.Address).Port, proxy.Ports);
        Assert.Equal(
            ["Content-Length, Content-Type, Host", "Authorization, Content-Length, Content-Type, Host"],
            _fcm.Asked.Select(asked => string.Join(", ", asked.Headers)));
    }

    // A service that is down

    [Fact]
    public async Task After_five_failures_the_service_is_left_alone_for_a_while()
    {
        _fcm.Reply = PlayedMapService.Break();
        for (var number = 0; number < 5; number++)
        {
            Assert.Equal(PushResult.Busy, (await PushAsync()).Result);
        }

        Assert.Equal(new PushAnswer(PushResult.Busy, TimeSpan.FromSeconds(10)), await PushAsync());
        Assert.Equal(5, _fcm.Pushes.Count);

        // One try after the pause, and it works again.
        _fcm.Reply = PlayedFcm.Taken;
        _clock.Advance(TimeSpan.FromSeconds(10));
        Assert.Equal(PushResult.Taken, (await PushAsync()).Result);
        Assert.Equal(PushResult.Taken, (await PushAsync()).Result);
        AssertLogged("Warning", "The push service failed, status (null). Failures in a row: 5");
    }

    [Fact]
    public async Task A_service_that_says_nothing_has_ten_seconds()
    {
        _fcm.Reply = PlayedMapService.Silence();

        var push = PushAsync();
        await _fcm.WaitForPushAsync();
        _clock.Advance(TimeSpan.FromSeconds(9.9));
        Assert.False(push.IsCompleted);
        _clock.Advance(TimeSpan.FromSeconds(0.1));

        Assert.Equal(new PushAnswer(PushResult.Busy), await push.WaitAsync(TimeSpan.FromSeconds(10), Cancellation));
    }

    [Fact]
    public async Task A_server_that_stops_ends_the_question_and_blames_nobody()
    {
        _fcm.Reply = PlayedMapService.Silence();
        using var stopping = new CancellationTokenSource();

        var push = PushAsync(cancellationToken: stopping.Token);
        await _fcm.WaitForPushAsync();
        await stopping.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => push);
        Assert.Empty(Lines("The push service failed"));
    }

    // The log

    [Fact]
    public async Task No_line_of_the_log_has_a_part_of_a_question()
    {
        var pem = JsonDocument.Parse(_fcm.KeyFile).RootElement.GetProperty("private_key").GetString()!.Split('\n')[1];
        await PushAsync();
        _fcm.Reply = PlayedFcm.Refuse(400, "INVALID_ARGUMENT", namesField: true);
        await PushAsync();
        _fcm.Reply = PlayedFcm.Refuse(503, "UNAVAILABLE", "UNAVAILABLE");
        await PushAsync();
        await _fcm.DisposeAsync();
        await PushAsync();

        Assert.Contains(_log.Lines, line => line.Contains("The push service failed, status 503", StringComparison.Ordinal));
        foreach (var secret in (string[])[Phone, Text, "access-1", "played-project-17", PlayedFcm.KeyId, "messages:send", "assertion", pem, _fcm.Address, Trip.ToString()])
        {
            Assert.DoesNotContain(_log.Lines, line => line.Contains(secret, StringComparison.Ordinal));
        }
    }

    // Which service works

    [Theory]
    [InlineData("Development", null, typeof(TestPushService), "Information The test provider keeps the pushes. No phone gets one")]
    [InlineData("Staging", null, typeof(TestPushService), "Information The test provider keeps the pushes. No phone gets one")]
    [InlineData("Staging", " ", typeof(TestPushService), "Information The test provider keeps the pushes. No phone gets one")]
    [InlineData("Production", null, typeof(NoPushService), "Information No push goes out, because Push:ServiceAccount is not set")]
    [InlineData("Staging", "good", typeof(FcmPushService), "Information The pushes go out through FCM")]
    [InlineData("Production", "good", typeof(FcmPushService), "Information The pushes go out through FCM")]
    [InlineData("Staging", "no json", typeof(NoPushService), "Error No push goes out, because Push:ServiceAccount is no key of a service account")]
    [InlineData("Production", "another type", typeof(NoPushService), "Error No push goes out, because Push:ServiceAccount is no key of a service account")]
    [InlineData("Production", "short key", typeof(NoPushService), "Error No push goes out, because Push:ServiceAccount is no key of a service account")]
    [InlineData("Production", "public half", typeof(NoPushService), "Error No push goes out, because Push:ServiceAccount is no key of a service account")]
    [InlineData("Production", "other project", typeof(NoPushService), "Error No push goes out, because Push:ServiceAccount is no key of a service account")]
    [InlineData("Production", "broken key", typeof(NoPushService), "Error No push goes out, because Push:ServiceAccount is no key of a service account")]
    public async Task A_server_starts_with_every_key_and_says_once_who_brings_the_pushes(string environment, string? key, Type service, string line)
    {
        using var weak = RSA.Create(1024);
        using var strong = RSA.Create(2048);
        var pem = strong.ExportPkcs8PrivateKeyPem();
        var file = key switch
        {
            "good" => PlayedFcm.KeyFileOf(pem),
            "another type" => PlayedFcm.KeyFileOf(pem, type: "authorized_user"),
            "short key" => PlayedFcm.KeyFileOf(weak.ExportPkcs8PrivateKeyPem()),
            "public half" => PlayedFcm.KeyFileOf(strong.ExportSubjectPublicKeyInfoPem()),
            "other project" => PlayedFcm.KeyFileOf(pem, project: "a/../b"),
            "broken key" => PlayedFcm.KeyFileOf(pem.Replace("\n", "", StringComparison.Ordinal)[..200]),
            _ => key,
        };
        var log = new CapturedLog();
        // A server of the development makes its tables at the start.
        var connection = environment == "Development" ? await server.CreateDatabaseAsync() : TaxiHost.NoDatabase;
        await using var host = new TaxiHost(connection, builder =>
        {
            builder.RunIn(environment);
            SilentSmsProvider.AddTo(builder);
            log.AddWithSettingsTo(builder);
            if (file is not null)
            {
                builder.UseSetting(ServiceAccount.Setting, file);
            }
        });

        Assert.IsType(service, host.Services.GetRequiredService<IPushService>());

        Assert.Equal([line], LinesOf(log).Where(entry => entry.Contains("push", StringComparison.OrdinalIgnoreCase)));
        Assert.DoesNotContain(log.Lines, entry => entry.Contains("played", StringComparison.Ordinal));
        Assert.DoesNotContain(log.Lines, entry => entry.Contains(pem.Split('\n')[1], StringComparison.Ordinal));
    }

    private Task<PushAnswer> PushAsync(PushMessage? push = null, CancellationToken? cancellationToken = null) => _service.HandOverAsync(
        push ?? Push("ntf.driver_arrived_rider", TimeSpan.FromHours(1), trip: Trip),
        new() { DeviceId = Guid.NewGuid(), Service = PushServiceName.Fcm, Token = Phone },
        cancellationToken ?? Cancellation);

    private PushMessage Push(string kind, TimeSpan life, Guid? id = null, Guid? trip = null, Guid? offer = null) => new()
    {
        NotificationId = id ?? Guid.CreateVersion7(_clock.GetUtcNow()),
        Kind = kind,
        Reader = kind.EndsWith("_rider", StringComparison.Ordinal) ? AccountKind.Rider : AccountKind.Driver,
        Text = Text,
        TripId = trip,
        OfferId = offer,
        EndsAt = _clock.GetUtcNow() + life,
    };

    private void AssertMessage(int number, string data, string life, string channel, string name) => AssertJson(
        $$"""
        {
          "message": {
            "fid": "{{Phone}}",
            "notification": { "body": "{{Text}}" },
            "data": {{data}},
            "android": { "priority": "HIGH", "ttl": "{{life}}", "notification": { "channel_id": "{{channel}}", "tag": "{{name}}" } }
          }
        }
        """,
        _fcm.Pushes[number].Message);

    private static void AssertJson(string expected, JsonElement actual) =>
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), JsonNode.Parse(actual.GetRawText())), actual.GetRawText());

    private void AssertLogged(string level, string message) => Assert.Contains($"{level} {message}", LinesOf(_log));

    private IEnumerable<string> Lines(string part) => LinesOf(_log).Where(line => line.Contains(part, StringComparison.Ordinal));

    private static IEnumerable<string> LinesOf(CapturedLog log) => log.Entries.Select(entry =>
        $"{entry.GetProperty("level").GetString()} {entry.GetProperty("message").GetString()}");

    /// <summary>Keeps the ports for which somebody asked it, and sends nobody through a proxy.</summary>
    private sealed class ListeningProxy : IWebProxy
    {
        private readonly ConcurrentBag<int> _ports = [];

        public IEnumerable<int> Ports => _ports;

        public ICredentials? Credentials { get; set; }

        public Uri? GetProxy(Uri destination) => null;

        public bool IsBypassed(Uri host)
        {
            _ports.Add(host.Port);
            return true;
        }
    }
}
