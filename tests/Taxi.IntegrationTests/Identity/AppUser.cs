using System.Net.Http.Json;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Messaging.Application;

namespace Taxi.IntegrationTests.Identity;

/// <summary>A person with an app on one device. It keeps the newest tokens, as an app does.</summary>
internal sealed partial class AppUser(IdentityServer server, string app, string phone, string language)
{
    public string Phone { get; } = phone;

    public bool IsRider => app == "rider";

    public Guid DeviceId { get; init; } = Guid.NewGuid();

    public string Language { get; set; } = language;

    /// <summary>The server that the app talks to.</summary>
    public TaxiHost Host { get; set; } = server.Host;

    public string AccessToken { get; private set; } = "";

    public string RefreshToken { get; private set; } = "";

    /// <summary>The same person with another phone.</summary>
    public AppUser OnAnotherDevice() => new(server, app, Phone, Language) { Host = Host };

    /// <summary>The messages to this number, the newest first.</summary>
    public IReadOnlyList<string> Messages() =>
        [.. Host.Services.GetRequiredService<ISentMessages>().Newest
            .Where(sent => sent.Message.To.Value == Phone).Select(sent => sent.Message.Text)];

    public Task<Answer> RequestCodeAsync(string? typed = null) => PostAsync("/auth/otp/request", new { phone = typed ?? Phone });

    /// <summary>Asks for a code and reads it from the newest message.</summary>
    public async Task<string> NewCodeAsync()
    {
        var before = Messages().Count;
        var answer = await RequestCodeAsync();
        Assert.True(answer.Status == System.Net.HttpStatusCode.OK, answer.Text);
        var messages = Messages();
        Assert.Equal(before + 1, messages.Count);
        return Code().Match(messages[0]).Value;
    }

    /// <summary>Asks for a deletion code: with the session, or with the number alone.</summary>
    public Task<Answer> RequestDeletionCodeAsync(string? typedPhone = null) => typedPhone is null
        ? PostNothingAsync("/rider/account/deletion/code")
        : PostAsync("/auth/account-deletion/code", new { phone = typedPhone });

    /// <summary>Asks for a deletion code and reads it from the newest message.</summary>
    public async Task<string> NewDeletionCodeAsync(string? typedPhone = null)
    {
        var before = Messages().Count;
        var answer = await RequestDeletionCodeAsync(typedPhone);
        Assert.True(answer.Status == System.Net.HttpStatusCode.OK, answer.Text);
        var messages = Messages();
        Assert.Equal(before + 1, messages.Count);
        return Code().Match(messages[0]).Value;
    }

    /// <summary>Deletes the account with a code: with the session, or with the number alone.</summary>
    public Task<Answer> DeleteAccountAsync(string code, string? typedPhone = null) => typedPhone is null
        ? PostAsync("/rider/account/deletion", new { code })
        : PostAsync("/auth/account-deletion", new { phone = typedPhone, code });

    /// <summary>Deletes the account with a new code.</summary>
    public async Task DeleteAccountAsync(bool byNumber = false)
    {
        var phone = byNumber ? Phone : null;
        Assert.Equal("204", Short(await DeleteAccountAsync(await NewDeletionCodeAsync(phone), phone)));
    }

    public async Task<Answer> VerifyAsync(string code) =>
        Keep(await PostAsync("/auth/otp/verify", new { phone = Phone, code, deviceId = DeviceId }));

    public async Task<Answer> SignInAsync()
    {
        var answer = await VerifyAsync(await NewCodeAsync());
        Assert.True(answer.Status == System.Net.HttpStatusCode.OK, answer.Text);
        return answer;
    }

    /// <summary>Signs in, and finishes the registration of a rider: with a name, and with the samples that the host has.</summary>
    public async Task<AppUser> EnterAsync()
    {
        if ((await SignInAsync()).Member("accountState") == "Registering")
        {
            await PostAsync("/rider/registration", new { name = "ليلى حداد" });
            Assert.Equal("Registering", (await AcceptAsync("Terms")).Member("accountState"));
            Assert.Equal("Active", (await AcceptAsync("PrivacyPolicy")).Member("accountState"));
        }

        return this;
    }

    /// <summary>Accepts a version of a document.</summary>
    public Task<Answer> AcceptAsync(string type, int number = 1) => PostAsync("/rider/consents", new { type, number });

    public async Task<Answer> RefreshAsync() => Keep(await RefreshAsync(RefreshToken));

    /// <summary>Sends a refresh token and does not keep the answer.</summary>
    public Task<Answer> RefreshAsync(string refreshToken, Guid? device = null) =>
        PostAsync("/auth/token/refresh", new { refreshToken, deviceId = device ?? DeviceId });

    public Task<Answer> SignOutAsync() => SendAsync(HttpMethod.Post, "/auth/sign-out", null);

    public Task<Answer> AskAsync(string path, string? accessToken = null) => SendAsync(HttpMethod.Get, path, null, accessToken);

    public Task<Answer> PostAsync(string path, object body) => SendAsync(HttpMethod.Post, path, body);

    /// <summary>Sends no body at all.</summary>
    public Task<Answer> PostNothingAsync(string path) => SendAsync(HttpMethod.Post, path, null);

    /// <summary>Sends a body as it stands, with more headers than an app always sends.</summary>
    public async Task<Answer> PostTextAsync(string path, string body, params (string Name, string Value)[] headers)
    {
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        return await SendAsync(HttpMethod.Post, path, content, null, headers);
    }

    /// <summary>Sends a request with a key, as an app does that may have to send it again.</summary>
    public async Task<Answer> PostOnceAsync(string path, Guid key, object body)
    {
        using var content = JsonContent.Create(body);
        return await SendAsync(HttpMethod.Post, path, content, null, ("Idempotency-Key", key.ToString()));
    }

    public Task<Answer> PutAsync(string path, object body) => SendAsync(HttpMethod.Put, path, body);

    public Task<Answer> DeleteAsync(string path) => SendAsync(HttpMethod.Delete, path, null);

    public Task<Answer> PatchAsync(string path, object body) => SendAsync(HttpMethod.Patch, path, body);

    /// <summary>What a path of the app answers: <c>200</c>, or the status with the code of the error.</summary>
    public async Task<string> TryAsync(string path) => Short(await AskAsync(path));

    public static string Short(Answer answer) => $"{(int)answer.Status} {answer.Member("code")}".Trim();

    public async Task<Answer> SendAsync(HttpMethod method, string path, object? body = null, string? accessToken = null)
    {
        using var content = body is null ? null : JsonContent.Create(body);
        return await SendAsync(method, path, content, accessToken, []);
    }

    private async Task<Answer> SendAsync(
        HttpMethod method, string path, HttpContent? content, string? accessToken, params (string Name, string Value)[] headers)
    {
        using var client = Host.CreateClient();
        var token = accessToken ?? AccessToken;
        return await client.SendAsync(
            method,
            "/api/v1" + path,
            content,
            [
                ("X-App", app), ("X-App-Version", "1.0.0"), ("X-App-Platform", "android"), ("Accept-Language", Language),
                .. token.Length == 0 ? [] : new[] { ("Authorization", "Bearer " + token) },
                .. headers,
            ]);
    }

    private Answer Keep(Answer answer)
    {
        // The refresh answers with the tokens alone, and the sign-in with the state beside them.
        var tokens = answer.Json.ValueKind == System.Text.Json.JsonValueKind.Object && answer.Json.TryGetProperty("tokens", out var inner)
            ? inner
            : answer.Json;
        if (tokens.ValueKind == System.Text.Json.JsonValueKind.Object && tokens.TryGetProperty("accessToken", out var access))
        {
            AccessToken = access.GetString()!;
            RefreshToken = tokens.GetProperty("refreshToken").GetString()!;
        }

        return answer;
    }

    [GeneratedRegex("[0-9]{6,8}", RegexOptions.CultureInvariant)]
    private static partial Regex Code();
}
