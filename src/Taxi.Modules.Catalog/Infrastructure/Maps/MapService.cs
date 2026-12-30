using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Taxi.Shared.Services;

namespace Taxi.Modules.Catalog.Infrastructure.Maps;

/// <summary>What the log calls a service.</summary>
internal enum MapServiceName
{
    Routes,
    Search,
}

/// <summary>Why a service gave no answer.</summary>
internal enum MapFailure
{
    /// <summary>Nobody took the call, or the connection ended before the answer did.</summary>
    NoConnection,

    /// <summary>The answer was not there in time.</summary>
    NoAnswerInTime,

    /// <summary>The status is none that an answer has.</summary>
    UnexpectedStatus,

    /// <summary>The body is not what the guide of the tool says.</summary>
    UnreadableAnswer,
}

/// <summary>
/// The one place that calls one service of the maps (PLAN-11 section 3.7). A question holds coordinates
/// or the text of a search. So it is in no line of the log and in no exception: a failure is a warning
/// with its kind, and the caller gets no answer.
/// </summary>
/// <param name="name">What the log calls the service.</param>
/// <param name="address">Where it is.</param>
/// <param name="patience">The longest wait for one answer, with its body.</param>
/// <param name="answers">The status codes that an answer has.</param>
/// <param name="clients">Makes the client.</param>
/// <param name="clock">The clock of the server.</param>
/// <param name="logger">The log.</param>
internal sealed partial class MapService(
    MapServiceName name,
    Uri address,
    TimeSpan patience,
    HttpStatusCode[] answers,
    IHttpClientFactory clients,
    TimeProvider clock,
    ILogger<MapService> logger)
{
    /// <summary>The name of the client, which logs nothing.</summary>
    public const string Client = "maps";

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectNullableAnnotations = true,
    };

    /// <summary>So many questions of one call are on their way at the same moment.</summary>
    private const int SideBySide = 8;

    private readonly ServicePause _pause = new(clock);

    /// <summary>
    /// Asks once. Null means that the service failed, or that it has failed so often that it is not
    /// asked now. The caller decides what that means.
    /// </summary>
    /// <param name="question">The path with its query, from the first slash on.</param>
    /// <param name="read">Makes the answer from the body. Null means that the body is not what the guide of the tool says.</param>
    /// <param name="cancellationToken">Ends the waiting because the caller is gone. That is no failure of the service.</param>
    public async Task<TAnswer?> AskAsync<TBody, TAnswer>(
        string question, Func<TBody, TAnswer?> read, CancellationToken cancellationToken)
        where TBody : class
        where TAnswer : class =>
        (await AskAllAsync<TBody, TAnswer>([question], (body, _) => read(body), cancellationToken))?[0];

    /// <summary>
    /// Asks some questions that make one answer together, side by side. All of them have the time of one, and they count as
    /// one call: the first failure ends the others, and it is one failure and one warning.
    /// </summary>
    /// <param name="questions">The paths with their queries, from the first slash on.</param>
    /// <param name="read">Makes the answer from the body, with the number of its question. Null means that the body is not what the guide of the tool says.</param>
    /// <param name="cancellationToken">Ends the waiting because the caller is gone. That is no failure of the service.</param>
    /// <returns>An answer for each question, or null when one of them has none.</returns>
    public async Task<IReadOnlyList<TAnswer>?> AskAllAsync<TBody, TAnswer>(
        IReadOnlyList<string> questions, Func<TBody, int, TAnswer?> read, CancellationToken cancellationToken)
        where TBody : class
        where TAnswer : class
    {
        if (_pause.Begin() is not { } call)
        {
            return null;
        }

        var (answers, failed) = (new TAnswer[questions.Count], new List<Result<TAnswer>>());
        try
        {
            using var inTime = new CancellationTokenSource(patience, clock);
            using var ending = CancellationTokenSource.CreateLinkedTokenSource(inTime.Token, cancellationToken);
            await Parallel.ForEachAsync(
                Enumerable.Range(0, questions.Count), new ParallelOptions { MaxDegreeOfParallelism = SideBySide }, async (number, _) =>
                {
                    var result = await CallAsync<TBody, TAnswer>(questions[number], body => read(body, number), ending.Token, cancellationToken);
                    if (result.Answer is { } answer)
                    {
                        answers[number] = answer;
                        return;
                    }

                    lock (failed)
                    {
                        failed.Add(result);
                    }

                    // The other calls end now, and their failures say nothing of the service.
                    await ending.CancelAsync();
                });
        }
        catch (OperationCanceledException)
        {
            _pause.Abandoned(call);
            throw;
        }

        if (failed is [var first, ..])
        {
            LogFailed(logger, name, first.Failure, first.Status, _pause.Failed(call));
            return null;
        }

        _pause.Succeeded();
        return answers;
    }

    /// <summary>
    /// Asks once for practice, as <see cref="AskAsync"/> does and with the same patience. A failure is
    /// none of the service for the people who ask: it counts for no pause and writes no warning.
    /// </summary>
    /// <returns>Whether the answer was there in time.</returns>
    public async Task<bool> PractiseAsync<TBody, TAnswer>(
        string question, Func<TBody, TAnswer?> read, CancellationToken cancellationToken)
        where TBody : class
        where TAnswer : class
    {
        using var inTime = new CancellationTokenSource(patience, clock);
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(inTime.Token, cancellationToken);
        return (await CallAsync(question, read, ending.Token, cancellationToken)).Answer is not null;
    }

    /// <param name="question">The path with its query.</param>
    /// <param name="read">Makes the answer from the body.</param>
    /// <param name="ending">Ends the call, because its time is over or because the caller is gone.</param>
    /// <param name="cancellationToken">Says that the caller is gone.</param>
    private async Task<Result<TAnswer>> CallAsync<TBody, TAnswer>(
        string question, Func<TBody, TAnswer?> read, CancellationToken ending, CancellationToken cancellationToken)
        where TBody : class
        where TAnswer : class
    {
        int? status = null;
        MapFailure failure;
        try
        {
            using var client = clients.CreateClient(Client);
            using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(address.AbsoluteUri.TrimEnd('/') + question));
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ending);
            status = (int)response.StatusCode;
            if (answers.Contains(response.StatusCode))
            {
                await using var stream = await response.Content.ReadAsStreamAsync(ending);
                if (await JsonSerializer.DeserializeAsync<TBody>(stream, Json, ending) is { } body && read(body) is { } answer)
                {
                    return new(answer, default, status);
                }

                failure = MapFailure.UnreadableAnswer;
            }
            else
            {
                failure = MapFailure.UnexpectedStatus;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The one of the client could name the question.
            throw new OperationCanceledException(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            failure = MapFailure.NoAnswerInTime;
        }
        catch (JsonException)
        {
            failure = MapFailure.UnreadableAnswer;
        }
        catch (Exception reason) when (reason is HttpRequestException or IOException)
        {
            // The reason names the host at most, but nobody can promise that for every one of them.
            failure = MapFailure.NoConnection;
        }

        return new(null, failure, status);
    }

    /// <summary>What became of one call. Without an answer the failure says why.</summary>
    private readonly record struct Result<TAnswer>(TAnswer? Answer, MapFailure Failure, int? Status)
        where TAnswer : class;

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "The map service {Service} failed: {Failure}, status {Status}. Failures in a row: {Failures}")]
    private static partial void LogFailed(ILogger logger, MapServiceName service, MapFailure failure, int? status, int failures);
}
