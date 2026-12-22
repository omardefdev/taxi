using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Persistence.Events;

namespace Taxi.IntegrationTests.Events;

/// <summary>Three classes test the events, each with a database of its own, so they can run at the same time.</summary>
public abstract class EventTestBase(TestDatabase database) : IClassFixture<TestDatabase>, IAsyncLifetime
{
    private protected Recorder Recorder { get; } = new();

    protected TestDatabase Database => database;

    private protected static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private protected static Action<IServiceCollection> Plain => services => services.AddEventHandler<RecordChanged, PlainHandler>();

    private protected static Action<IServiceCollection> Writing =>
        services => services.AddInboxEventHandler<ReceiverDbContext, RecordChanged, WritingHandler>();

    private protected static Action<EventOptions> Quick => options =>
    {
        options.FirstPause = TimeSpan.FromMilliseconds(100);
        options.PollInterval = TimeSpan.FromMilliseconds(20);
        options.MaxAttempts = 4;
    };

    public async ValueTask InitializeAsync() => await EventHost.CreateTablesAsync(database);

    public ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        return ValueTask.CompletedTask;
    }

    private protected Task<TaxiHost> StartAsync(
        string name, Action<IServiceCollection>? handlers = null, Action<EventOptions>? options = null) =>
        EventHost.StartAsync(database.Connection, name, Recorder, handlers, options);

    private protected void AssertOrderAndNoOverlap(string[] keys, int count)
    {
        Assert.Equal(keys.Length * count, Recorder.Calls.Count);
        Assert.All(keys, key =>
        {
            var calls = Recorder.Calls.Where(call => call.Envelope.OrderingKey == key).OrderBy(call => call.Start).ToList();
            Assert.Equal(Enumerable.Range(1, count).Select(number => (long)number), calls.Select(call => call.Envelope.Sequence));
            Assert.All(calls.Zip(calls.Skip(1)), pair => Assert.True(pair.First.End <= pair.Second.Start));
        });
    }

    private protected Task WaitForHandledAsync(long count) => EventHost.WaitUntilAsync(async () =>
        await database.QueryAsync<long>("SELECT count(*) FROM sender.outbox_events WHERE handled_at IS NOT NULL") is [var handled]
        && handled == count);

    private protected Task<List<long>> CountAsync(string table) => database.QueryAsync<long>($"SELECT count(*) FROM {table}");

    private protected Task<List<string>> StateAsync(string expression) => StateAsync<string>(expression);

    private protected Task<List<T>> StateAsync<T>(string expression) =>
        database.QueryAsync<T>($"SELECT {expression} FROM sender.outbox_events ORDER BY sequence");
}
