namespace Taxi.Host;

/// <summary>The body of <c>GET /health</c> and <c>GET /health/ready</c>.</summary>
public sealed record HealthResponse(string Status)
{
    /// <summary>The process runs and answers requests.</summary>
    public static HealthResponse Ok { get; } = new("ok");

    /// <summary>The process runs, and the database cannot be reached.</summary>
    public static HealthResponse Unavailable { get; } = new("unavailable");
}
