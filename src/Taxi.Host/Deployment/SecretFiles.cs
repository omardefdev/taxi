namespace Taxi.Host.Deployment;

/// <summary>
/// Settings that come as files, one file for each, because a value of the environment of a process shows in a
/// listing of the containers (PLAN-13 section 3.7). <c>Identity__SigningKeys__Current</c> is the name of a file.
/// </summary>
internal static class SecretFiles
{
    /// <summary>The setting with the folder. Without it there are no files.</summary>
    public const string FolderSetting = "Secrets:Folder";

    /// <summary>A file goes before every other source. A folder that is named and missing stops the start.</summary>
    public static void AddSecretFiles(this ConfigurationManager configuration)
    {
        if (configuration[FolderSetting] is { Length: > 0 } folder)
        {
            configuration.AddKeyPerFile(folder, optional: false);
        }
    }
}
