namespace Taxi.Modules.Catalog.Domain;

/// <summary>That a rider asked for estimates, for the limit of the requests. It holds no place.</summary>
internal sealed class EstimateRequest
{
    /// <summary>A rider sends so many requests in <see cref="Window"/>. Each one can ask the route service.</summary>
    public const int Most = 30;

    public static readonly TimeSpan Window = TimeSpan.FromMinutes(5);

    public required Guid Id { get; init; }

    public required Guid RiderId { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }
}
