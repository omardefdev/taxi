using System.Collections.Concurrent;
using System.Net;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Logging;
using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>
/// Plays one service of the maps on a free port of this computer. The server calls it as it calls the
/// real one, so a test sees the address of a call as it goes over the line.
/// </summary>
internal sealed class PlayedMapService : IAsyncDisposable
{
    // Only a test that fails waits so long. Without it the test would never end.
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly ConcurrentQueue<string> _questions = new();
    private readonly SemaphoreSlim _arrived = new(0);
    private readonly WebApplication _app;

    private PlayedMapService()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        // The question for the match of 500 places is longer than the 8 kilobytes that a server of the framework reads.
        builder.WebHost.ConfigureKestrel(options =>
            (options.Limits.MaxRequestLineSize, options.Limits.MaxRequestBufferSize) = (64 * 1024, 128 * 1024));
        _app = builder.Build();
        _app.Run(context =>
        {
            _questions.Enqueue(context.Features.GetRequiredFeature<IHttpRequestFeature>().RawTarget);
            _arrived.Release();
            return Reply(context);
        });
    }

    /// <summary>Where it listens. The address stays the same when nobody listens there any more.</summary>
    public string Address { get; private set; } = "";

    /// <summary>The path and the query of every call, as they arrived.</summary>
    public IReadOnlyList<string> Questions => [.. _questions];

    /// <summary>What the next calls get.</summary>
    public RequestDelegate Reply { get; set; } = Body(HttpStatusCode.NotFound, "");

    public static async Task<PlayedMapService> StartAsync()
    {
        var service = new PlayedMapService();
        await service._app.StartAsync(TestContext.Current.CancellationToken);
        service.Address = service._app.Urls.Single();
        return service;
    }

    /// <summary>Waits until one more call is here.</summary>
    public async Task WaitForQuestionAsync() =>
        Assert.True(await _arrived.WaitAsync(Patience, TestContext.Current.CancellationToken), "No call arrived.");

    /// <summary>An answer from the folder of the played answers.</summary>
    public static RequestDelegate Recorded(string file, HttpStatusCode status = HttpStatusCode.OK) =>
        Body(status, Text(file));

    /// <summary>The text of a played answer.</summary>
    public static string Text(string file) => Repository.Read($"tests/Taxi.IntegrationTests/Catalog/Answers/{file}");

    public static RequestDelegate Body(HttpStatusCode status, string text) => Bytes(status, Encoding.UTF8.GetBytes(text));

    public static RequestDelegate Bytes(HttpStatusCode status, byte[] body) => async context =>
    {
        context.Response.StatusCode = (int)status;
        context.Response.ContentType = "application/json";
        await context.Response.Body.WriteAsync(body);
    };

    /// <summary>An answer without a body.</summary>
    public static RequestDelegate Status(HttpStatusCode status) => context =>
    {
        context.Response.StatusCode = (int)status;
        return Task.CompletedTask;
    };

    /// <summary>Sends the caller to the same path of another address.</summary>
    public static RequestDelegate Redirect(string address) => context =>
    {
        context.Response.Redirect(address + context.Request.Path);
        return Task.CompletedTask;
    };

    /// <summary>Says nothing, or stops after a part of the body, until the caller goes away.</summary>
    public static RequestDelegate Silence(string part = "") => async context =>
    {
        if (part.Length > 0)
        {
            await context.Response.WriteAsync(part);
            await context.Response.Body.FlushAsync();
        }

        await Task.Delay(Patience, context.RequestAborted).ContinueWith(_ => { }, TaskScheduler.Default);
        context.Abort();
    };

    /// <summary>Ends the connection without an answer, or after a part of the body.</summary>
    public static RequestDelegate Break(string part = "") => async context =>
    {
        if (part.Length > 0)
        {
            await context.Response.WriteAsync(part);
            await context.Response.Body.FlushAsync();
        }

        context.Abort();
    };

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        _arrived.Dispose();
    }
}
