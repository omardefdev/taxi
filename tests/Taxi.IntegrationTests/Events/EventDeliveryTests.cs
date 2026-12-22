using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Persistence.Events;

namespace Taxi.IntegrationTests.Events;

/// <summary>PLAN-04 section 3.4: nothing is lost, at least once, order per key, no blocking.</summary>
public sealed class EventDeliveryTests(TestDatabase database) : EventTestBase(database)
{
    // Nothing is lost

    [Fact]
    public async Task An_event_that_a_stopped_server_did_not_finish_is_delivered_after_the_restart()
    {
        var started = new TaskCompletionSource();
        Recorder.Behaviour = async (_, stopping) =>
        {
            started.TrySetResult();
            await Task.Delay(Timeout.Infinite, stopping);
        };
        await using (var before = await StartAsync("before", Plain))
        {
            await before.PublishAsync("a");
            await started.Task.WaitAsync(TimeSpan.FromSeconds(10), Cancellation);
        }

        Assert.Equal(["0"], await StateAsync("concat(attempts, handled_at)"));
        Recorder.Behaviour = (_, _) => Task.CompletedTask;
        await using var after = await StartAsync("after", Plain);

        await WaitForHandledAsync(1);
        Assert.Equal(["before", "after"], Recorder.Calls.Select(call => call.Host));
        Assert.Single(Recorder.Calls.Select(call => call.Envelope.EventId).Distinct());
    }

    [Fact]
    public async Task A_crash_between_the_handler_and_its_mark_delivers_the_event_again_and_changes_nothing()
    {
        // The handler has committed. Then the connection of the dispatcher ends, as in a crash, before it writes its mark.
        await using (var crashing = await StartAsync(
            "crashing",
            services =>
            {
                Writing(services);
                services.AddEventHandler<RecordChanged, CrashingHandler>();
            },
            options => options.DatabasePause = TimeSpan.FromHours(1)))
        {
            await crashing.PublishAsync("a");
            await EventHost.WaitUntilAsync(() => Recorder.Crashed);
        }

        Assert.Equal(["0"], await StateAsync("concat(attempts, handled_at)"));
        Assert.Equal([1L], await CountAsync("receiver.inbox_events"));

        await using var after = await StartAsync("after", Writing);

        await WaitForHandledAsync(1);
        Assert.Equal([1L], await CountAsync("receiver.received_rows"));
    }

    // At least once

    [Fact]
    public async Task An_event_that_comes_twice_changes_something_only_once()
    {
        await using var host = await StartAsync("one", Writing, Quick);
        await host.PublishAsync("a", 3);
        await WaitForHandledAsync(3);

        await Database.ExecuteAsync("UPDATE sender.outbox_events SET handled_at = NULL, completed_handlers = '{}'");

        await WaitForHandledAsync(3);
        Assert.Equal([1L, 2L, 3L], await Database.QueryAsync<long>("SELECT number FROM receiver.received_rows ORDER BY number"));
        Assert.Equal([3L], await CountAsync("receiver.inbox_events"));
    }

    [Fact]
    public async Task A_handler_that_fails_after_its_write_leaves_no_row_and_no_note()
    {
        Recorder.Behaviour = (_, _) => throw new InvalidOperationException("after the write");
        await using var host = await StartAsync("one", Writing, Quick);

        await host.PublishAsync("a");

        await EventHost.WaitUntilAsync(async () => await StateAsync<bool>("parked_at IS NOT NULL") is [true]);
        Assert.Equal(4, Recorder.Calls.Count);
        Assert.Equal([0L], await CountAsync("receiver.received_rows"));
        Assert.Equal([0L], await CountAsync("receiver.inbox_events"));
    }

    [Fact]
    public async Task A_handler_that_is_done_is_not_called_again_because_another_one_failed()
    {
        var failures = 2;
        Recorder.Behaviour = (_, _) => Interlocked.Decrement(ref failures) >= 0
            ? throw new InvalidOperationException()
            : Task.CompletedTask;
        await using var host = await StartAsync(
            "one", services => Plain(services.AddEventHandler<RecordChanged, CountingHandler>()), Quick);

        await host.PublishAsync("a");

        await WaitForHandledAsync(1);
        Assert.Equal(3, Recorder.Calls.Count);
        Assert.Equal(1, Recorder.Counted);
    }

    // Order per key

    [Fact]
    public async Task Events_of_one_key_are_handled_in_the_order_of_their_sequence()
    {
        Recorder.Behaviour = (_, cancellationToken) => Task.Delay(5, cancellationToken);
        await using var host = await StartAsync("one", Plain);

        await Task.WhenAll(host.PublishAsync("a", 20), host.PublishAsync("b", 20), host.PublishAsync("c", 20));

        await WaitForHandledAsync(60);
        AssertOrderAndNoOverlap(["a", "b", "c"], 20);
    }

    // No blocking

    [Fact]
    public async Task A_failing_event_is_tried_again_with_a_growing_pause_then_parked_and_holds_back_only_its_key()
    {
        var log = new CapturedLog();
        Recorder.Behaviour = (envelope, _) => envelope.Data is { Key: "bad", Number: 1 }
            ? throw new InvalidOperationException("no")
            : Task.CompletedTask;
        await using var host = await EventHost.StartAsync(Database.Connection, "one", Recorder, Plain, Quick, log.AddTo);

        await host.PublishAsync("bad", 2);
        await host.PublishAsync("good", 5);

        await WaitForHandledAsync(6);
        var calls = Recorder.Calls;
        var tries = calls.Where(call => call.Envelope.Data is { Key: "bad", Number: 1 }).ToList();
        var next = Assert.Single(calls, call => call.Envelope.Data is { Key: "bad", Number: 2 });
        Assert.Equal(4, tries.Count);
        Assert.All([100, 200, 400], (pause, index) => Assert.True(
            Stopwatch.GetElapsedTime(tries[index].End, tries[index + 1].Start) >= TimeSpan.FromMilliseconds(pause),
            $"The pause after failure {index + 1} was shorter than {pause} ms."));
        Assert.All(calls.Where(call => call.Envelope.Data.Key == "good"), call => Assert.True(call.End < tries[^1].Start));
        Assert.True(next.Start > tries[^1].End);

        Assert.Equal(
            [$"4 {typeof(PlainHandler).FullName}: InvalidOperationException"],
            await Database.QueryAsync<string>(
                "SELECT concat_ws(' ', attempts, last_error) FROM sender.outbox_events WHERE parked_at IS NOT NULL AND handled_at IS NULL"));
        var error = Assert.Single(log.Entries, entry => entry.GetProperty("level").GetString() == "Error"
            && entry.GetProperty("category").GetString() == "Taxi.Persistence.Events.EventDelivery");
        Assert.Contains("is parked after 4 attempts", error.GetProperty("message").GetString(), StringComparison.Ordinal);
        Assert.Equal(tries[0].Envelope.EventId.ToString(), error.GetProperty("data").GetProperty("eventId").GetString());
    }

    [Fact]
    public async Task A_handler_that_does_not_come_back_has_failed()
    {
        var first = true;
        Recorder.Behaviour = (_, cancellationToken) =>
        {
            var wait = first;
            first = false;
            return wait ? Task.Delay(Timeout.Infinite, cancellationToken) : Task.CompletedTask;
        };
        await using var host = await StartAsync("one", Plain, options =>
        {
            Quick(options);
            options.HandlerTimeout = TimeSpan.FromMilliseconds(100);
        });

        await host.PublishAsync("a");

        await WaitForHandledAsync(1);
        Assert.Equal([1], await StateAsync<int>("attempts"));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(5, 16)]
    [InlineData(10, 512)]
    [InlineData(11, 600)]
    [InlineData(1000, 600)]
    public void The_pause_doubles_up_to_ten_minutes(int failures, int seconds)
    {
        Assert.Equal(TimeSpan.FromSeconds(seconds), new EventOptions().PauseAfter(failures));
    }
}
