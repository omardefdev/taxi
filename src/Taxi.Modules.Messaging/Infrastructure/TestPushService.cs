using Taxi.Modules.Messaging.Application.Pushes;
using Taxi.Shared.Identity;

namespace Taxi.Modules.Messaging.Infrastructure;

/// <summary>
/// Sends nothing. The last pushes stay in the memory of this server, where the team reads them on <c>/dev/sms</c>. It
/// stands in the place of FCM while no key is there, and never in <c>Production</c>.
/// </summary>
internal sealed class TestPushService(TimeProvider clock) : IPushService, ISentPushes
{
    /// <summary>As many as the test provider of SMS keeps.</summary>
    public const int Kept = TestSmsProvider.Kept;

    private readonly Lock _lock = new();
    private readonly LinkedList<SentPush> _pushes = new();

    public bool IsThere => true;

    public IReadOnlyList<SentPush> Newest
    {
        get
        {
            lock (_lock)
            {
                return [.. _pushes];
            }
        }
    }

    public Task<PushAnswer> HandOverAsync(PushMessage push, PushAddress address, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _pushes.AddFirst(new SentPush(clock.GetUtcNow(), push));
            if (_pushes.Count > Kept)
            {
                _pushes.RemoveLast();
            }
        }

        return Task.FromResult(new PushAnswer(PushResult.Taken));
    }
}
