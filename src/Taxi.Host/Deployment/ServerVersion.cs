using System.Reflection;

namespace Taxi.Host.Deployment;

/// <summary>The version of this build: the commit that it was made from (PLAN-13 section 3.3).</summary>
internal sealed partial class ServerVersion(string text)
{
    /// <summary>What a build says that nobody gave a version, such as the one of a developer.</summary>
    public const string None = "none";

    /// <summary>The commit, or <see cref="None"/>.</summary>
    public string Text { get; } = text;

    /// <summary>The build writes it into the program, so no setting of an environment can change it.</summary>
    public static ServerVersion OfThisBuild { get; } = Of(typeof(ServerVersion).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>());

    public static ServerVersion Of(IEnumerable<AssemblyMetadataAttribute> metadata) =>
        new(metadata.FirstOrDefault(entry => entry.Key == "TaxiVersion")?.Value is { Length: > 0 } text ? text : None);

    /// <summary>The line of the log at the start of the server.</summary>
    public void LogStart(ILogger logger)
    {
        if (Text == None)
        {
            LogWithoutVersion(logger);
        }
        else
        {
            LogVersion(logger, Text);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "The server starts with the version {Version}")]
    private static partial void LogVersion(ILogger logger, string version);

    [LoggerMessage(Level = LogLevel.Information, Message = "The server starts without a version")]
    private static partial void LogWithoutVersion(ILogger logger);
}
