using System.Diagnostics;
using Taxi.IntegrationTests.Support;
using Taxi.Persistence.Events;

namespace Taxi.IntegrationTests.Events;

/// <summary>PLAN-04 section 3.4: fast, and two instances on one database.</summary>
public sealed class EventServerTests(TestDatabase database) : EventTestBase(database)
{
    // Fast

    [Fact]
    public async Task An_event_is_handled_within_two_seconds_of_its_commit()
    {
        await using var host = await StartAsync("one", Plain);

        for (var number = 0; number < 10; number++)
        {
            await AssertHandledWithinTwoSecondsAsync(host, "key" + number);
        }
    }

    [Fact]
    public async Task An_event_of_another_server_is_handled_within_two_seconds_too()
    {
        // No signal reaches the second server, so it has to look by itself.
        await using var sender = await StartAsync("sender", options: EventHost.NoDelivery);
        await using var receiver = await StartAsync("receiver", Plain);

        for (var number = 0; number < 4; number++)
        {
            await AssertHandledWithinTwoSecondsAsync(sender, "key" + number);
        }
    }

    // Two instances

    [Fact]
    public async Task Two_servers_on_one_database_share_the_events_and_keep_the_order_of_each_key()
    {
        // The plain handler, because the inbox would hide an event that both servers take.
        string[] keys = [.. Enumerable.Range(0, 12).Select(number => "key" + number)];
        // Each worker of a server waits with one event. One more than the workers of one server says that both have begun.
        // Without that a server that starts late on a busy computer finds nothing to do.
        var waiting = 0;
        var bothBegan = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Recorder.Behaviour = async (_, cancellationToken) =>
        {
            if (Interlocked.Increment(ref waiting) > new EventOptions().Workers)
            {
                bothBegan.TrySetResult();
            }

            await bothBegan.Task.WaitAsync(cancellationToken);
            await Task.Delay(25, cancellationToken);
        };
        await using (var sender = await StartAsync("sender", options: EventHost.NoDelivery))
        {
            await Task.WhenAll(keys.Select(key => sender.PublishAsync(key, 20)));
        }

        var hosts = await Task.WhenAll(StartAsync("first", Plain), StartAsync("second", Plain));
        try
        {
            await WaitForHandledAsync(240);
        }
        finally
        {
            await Task.WhenAll(hosts.Select(host => host.DisposeAsync().AsTask()));
        }

        Assert.Equal(["first", "second"], Recorder.Calls.Select(call => call.Host).Distinct().Order());
        AssertOrderAndNoOverlap(keys, 20);
    }

    private async Task AssertHandledWithinTwoSecondsAsync(TaxiHost sender, string key)
    {
        await sender.PublishAsync(key);
        var committed = Stopwatch.GetTimestamp();
        await EventHost.WaitUntilAsync(() => Recorder.Calls.Any(call => call.Envelope.OrderingKey == key));
        var call = Recorder.Calls.Single(call => call.Envelope.OrderingKey == key);
        Assert.True(call.End < committed || Stopwatch.GetElapsedTime(committed, call.End) < TimeSpan.FromSeconds(2));
    }
}
