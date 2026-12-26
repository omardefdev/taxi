using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Catalog.Application.Search;
using Taxi.Modules.Catalog.Infrastructure.Maps;
using Taxi.Shared.Requests;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>D-328: the server practises the search after its start, so that nobody pays for the first use of its code.</summary>
public sealed class SearchPracticeTests : IAsyncLifetime
{
    private const string Category = "Taxi.Modules.Catalog.Infrastructure.Maps.SearchPractice";

    private PlayedMaps _maps = null!;
    private TaxiHost? _host;

    public async ValueTask InitializeAsync() => _maps = await PlayedMaps.StartAsync();

    public async ValueTask DisposeAsync()
    {
        if (_host is not null)
        {
            await _host.DisposeAsync();
        }

        await _maps.DisposeAsync();
    }

    [Fact]
    public async Task One_answer_in_time_is_enough_and_the_question_is_that_of_a_person()
    {
        _maps.Search.Reply = PlayedMapService.Recorded("search.json");

        Start(TimeSpan.FromMilliseconds(1));
        Assert.Equal("Information The search answers in time, at try 1 after the start", await SaidAsync());

        var practised = Assert.Single(_maps.Search.Questions);
        Assert.NotNull(await SearchAsync("ساحة"));
        Assert.Equal([practised, practised], _maps.Search.Questions);
        Assert.Empty(_maps.Routes.Questions);
    }

    [Fact]
    public async Task It_tries_again_until_the_search_answers_and_no_failure_counts_for_the_people()
    {
        // More than the five failures that begin a pause.
        _maps.Search.Reply = PlayedMapService.Break();
        Start(TimeSpan.FromMilliseconds(1));
        for (var arrived = 0; arrived < 8; arrived++)
        {
            await _maps.Search.WaitForQuestionAsync();
        }

        _maps.Search.Reply = PlayedMapService.Recorded("search.json");

        Assert.NotNull(await SearchAsync("ساحة"));
        Assert.StartsWith("Information The search answers in time, at try ", await SaidAsync(), StringComparison.Ordinal);
        Assert.Empty(_maps.Warnings());
    }

    [Fact]
    public async Task An_answer_after_the_patience_of_a_search_is_no_answer()
    {
        _maps.Clock.MovesPauses = true;
        _maps.Search.Reply = PlayedMapService.Silence("""{"features":[""");
        Start(TimeSpan.FromSeconds(5));
        await _maps.Search.WaitForQuestionAsync();

        _maps.Clock.Advance(MapServices.SearchPatience - TimeSpan.FromMilliseconds(1));
        Assert.Single(_maps.Search.Questions);
        _maps.Search.Reply = PlayedMapService.Recorded("search.json");
        // Each round ends the wait that is there: first for the answer, and then for the next try.
        using var ending = Ending();
        while (_maps.Search.Questions.Count < 2)
        {
            _maps.Clock.Advance(TimeSpan.FromSeconds(1));
            await Task.Delay(10, ending.Token);
        }

        Assert.Equal("Information The search answers in time, at try 2 after the start", await SaidAsync());
    }

    [Fact]
    public async Task Without_an_answer_it_ends_with_one_warning_and_the_server_goes_on()
    {
        _maps.Search.Reply = PlayedMapService.Body(HttpStatusCode.OK, "<html>");
        Start(TimeSpan.FromMilliseconds(1), tries: 3);

        Assert.Equal("Warning The search gave no answer in time after the start, in 3 tries", await SaidAsync());
        Assert.Equal(3, _maps.Search.Questions.Count);
        using var client = _host!.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(new Uri("/health", UriKind.Relative), TestContext.Current.CancellationToken)).StatusCode);
    }

    /// <summary>The check of the container of the search gives it 170 seconds to start (deploy/compose.yaml).</summary>
    [Fact]
    public void It_goes_on_for_longer_than_the_search_may_need_to_start()
    {
        var options = new SearchPracticeOptions();

        Assert.Equal((60, 5), (options.Tries, options.Interval.TotalSeconds));
    }

    private void Start(TimeSpan interval, int tries = 60)
    {
        // Only the test of the patience moves the time by itself.
        _maps.Clock.MovesPauses = interval > TimeSpan.FromSeconds(1);
        _host = _maps.Host(services => services.Configure<SearchPracticeOptions>(practice => (practice.Tries, practice.Interval) = (tries, interval)));
        _ = _host.Services;
    }

    private Task<IReadOnlyList<MapPlace>?> SearchAsync(string text) => _host!.Services
        .GetRequiredService<IMapSearch>().SearchAsync(text, null, 10, Language.Arabic, TestContext.Current.CancellationToken);

    /// <summary>Only a test that fails waits so long.</summary>
    private static CancellationTokenSource Ending()
    {
        var ending = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        ending.CancelAfter(TimeSpan.FromSeconds(10));
        return ending;
    }

    /// <summary>The one line that the practice writes, when it is there.</summary>
    private async Task<string> SaidAsync()
    {
        using var ending = Ending();
        while (true)
        {
            var lines = _maps.Log.Entries.Where(entry => entry.GetProperty("category").GetString() == Category).ToList();
            if (lines.Count > 0)
            {
                var line = Assert.Single(lines);
                return $"{line.GetProperty("level").GetString()} {line.GetProperty("message").GetString()}";
            }

            await Task.Delay(10, ending.Token);
        }
    }
}
