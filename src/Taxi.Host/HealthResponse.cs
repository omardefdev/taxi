namespace Taxi.Host;

/// <summary>The body of <c>GET /health</c> and <c>GET /health/ready</c>.</summary>
/// <param name="Status">Whether the server does what the path asks for.</param>
/// <param name="Version">The version of the build, or <c>none</c>.</param>
public sealed record HealthResponse(string Status, string Version)
{
    /// <summary>The process runs and answers requests.</summary>
    public static HealthResponse Ok(string version) => new("ok", version);

    /// <summary>The process runs, and the database cannot be reached.</summary>
    public static HealthResponse Unavailable(string version) => new("unavailable", version);
}
