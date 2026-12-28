namespace Taxi.Persistence.Store;

/// <summary>How a server waits for the fast store.</summary>
internal sealed class FastStoreOptions
{
    /// <summary>The longest wait for an answer. After it the store counts as away, and nobody waits for it again.</summary>
    public TimeSpan Patience { get; set; } = TimeSpan.FromSeconds(2);

    /// <summary>The pause between two looks at the store. It is there again one look after its return.</summary>
    public TimeSpan Pause { get; set; } = TimeSpan.FromSeconds(1);
}
