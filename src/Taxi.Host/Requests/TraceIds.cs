using System.Diagnostics;

namespace Taxi.Host.Requests;

/// <summary>The one identifier that connects an error, the log lines and the audit record of a request.</summary>
internal static class TraceIds
{
    /// <summary>The trace of the running work, or null outside of a request and of an event.</summary>
    public static string? Current => Activity.Current?.TraceId.ToHexString();
}
