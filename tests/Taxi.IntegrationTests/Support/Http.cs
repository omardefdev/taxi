using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Taxi.IntegrationTests.Support;

/// <summary>A request as an app sends it, and the answer with its body as JSON.</summary>
internal static class Http
{
    public static readonly (string Name, string Value)[] RiderApp =
        [("X-App", "rider"), ("X-App-Version", "1.0.0"), ("X-App-Platform", "android")];

    public static async Task<Answer> SendAsync(
        this HttpClient client,
        HttpMethod method,
        string path,
        HttpContent? content,
        params (string Name, string Value)[] headers)
    {
        using var request = new HttpRequestMessage(method, new Uri(path, UriKind.Relative)) { Content = content };
        foreach (var (name, value) in headers)
        {
            Assert.True(request.Headers.TryAddWithoutValidation(name, value));
        }

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return new(response.StatusCode, response.Content.Headers.ContentType, text, response.Headers);
    }

    public static Task<Answer> AskAsync(this HttpClient client, string path, params (string Name, string Value)[] headers) =>
        client.SendAsync(HttpMethod.Get, path, null, headers);
}

internal sealed record Answer(HttpStatusCode Status, MediaTypeHeaderValue? MediaType, string Text, HttpResponseHeaders Headers)
{
    public JsonElement Json { get; } = Text.StartsWith('{') ? JsonDocument.Parse(Text).RootElement : default;

    public string? Member(string name) =>
        Json.ValueKind == JsonValueKind.Object && Json.TryGetProperty(name, out var value) ? value.ToString() : null;

    /// <summary>The seconds after which the same request may come again.</summary>
    public double? PauseSeconds => Headers.RetryAfter?.Delta?.TotalSeconds;

    /// <summary>The refused fields as <c>field: code</c>.</summary>
    public IEnumerable<string> FieldErrors() =>
        from field in Json.GetProperty("errors").EnumerateObject()
        from error in field.Value.EnumerateArray()
        select $"{field.Name}: {error.GetProperty("code").GetString()}";
}
