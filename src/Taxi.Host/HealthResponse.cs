namespace Taxi.Host;

/// <summary>The body of <c>GET /health</c>.</summary>
public sealed record HealthResponse(string Status)
{
    /// <summary>The process runs and answers requests.</summary>
    public static HealthResponse Ok { get; } = new("ok");
}
