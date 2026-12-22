using System.Globalization;
using System.Text.RegularExpressions;

namespace Taxi.Shared.Events;

/// <summary>The parts of the name of an event.</summary>
/// <param name="Module">The module that publishes it, in lower case.</param>
/// <param name="Version">The version of the body.</param>
public sealed partial record EventName(string Module, int Version)
{
    /// <summary>Reads a name. Fails when it does not have its form or names no module.</summary>
    public static EventName Parse(string name)
    {
        var match = Form().Match(name);
        var module = match.Groups["module"].Value;
        return match.Success
            ? new(module, int.Parse(match.Groups["version"].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture))
            : throw new FormatException($"'{name}' is not a name of the form <module>.<entity>.<past verb>.v<n>.");
    }

    [GeneratedRegex(
        @"\A(?<module>[a-z]+)\.[a-z]+(_[a-z]+)*\.[a-z]+(_[a-z]+)*\.v(?<version>[1-9][0-9]{0,3})\z",
        RegexOptions.CultureInvariant)]
    private static partial Regex Form();
}
