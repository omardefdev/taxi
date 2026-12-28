using System.Text.RegularExpressions;

namespace Taxi.IntegrationTests.Support;

/// <summary>The images of compose.dev.yaml, so that the tests run what a developer runs.</summary>
internal static partial class DevelopmentImages
{
    /// <param name="service">The name of the service in the file.</param>
    public static string Of(string service)
    {
        var text = File.ReadAllText(Path.Combine(Repository.Root, "compose.dev.yaml"));
        var found = Services().Matches(text).Single(match => match.Groups["service"].Value == service);
        return found.Groups["image"].Value;
    }

    // A service, and the first image below it before the next service.
    [GeneratedRegex(@"^  (?<service>[a-z]+):\r?\n(?:(?!  [a-z]+:).*\n)*?    image: (?<image>\S+)", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex Services();
}
