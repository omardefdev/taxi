using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.OpenApi;

/// <summary>A file under <c>api/</c> that holds what the server describes.</summary>
internal static class DescribedFile
{
    /// <summary>Set by <c>tools/api.py write</c>.</summary>
    private const string WriteVariable = "TAXI_WRITE_API";

    /// <summary>Compares the file with what the server describes now, after writing it when the tool asks for that.</summary>
    public static async Task CompareAsync(string name, string described)
    {
        if (Environment.GetEnvironmentVariable(WriteVariable) == "1")
        {
            await File.WriteAllTextAsync(Path.Combine(Repository.Root, name), described, TestContext.Current.CancellationToken);
        }

        Assert.True(
            Repository.Read(name).ReplaceLineEndings("\n") == described,
            $"{name} is not what the server describes. Run: python tools/api.py write. Then read the change.");
    }
}
