using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Taxi.Shared.Requests;

/// <summary>The version of an app: three numbers, for example <c>1.2.0</c>. 1.10.0 is newer than 1.9.0.</summary>
public sealed partial record AppVersion(int Major, int Minor, int Patch) : IComparable<AppVersion>, IFormattable
{
    /// <summary>Reads exactly three numbers without leading zeros. Nothing else is a version.</summary>
    public static bool TryParse(string? text, [NotNullWhen(true)] out AppVersion? version)
    {
        var match = Form().Match(text ?? "");
        version = match.Success ? new(Number(match, 1), Number(match, 2), Number(match, 3)) : null;
        return match.Success;
    }

    public int CompareTo(AppVersion? other) =>
        other is null ? 1 : (Major, Minor, Patch).CompareTo((other.Major, other.Minor, other.Patch));

    public static bool operator <(AppVersion left, AppVersion right) => left.CompareTo(right) < 0;

    public static bool operator >(AppVersion left, AppVersion right) => left.CompareTo(right) > 0;

    public static bool operator <=(AppVersion left, AppVersion right) => left.CompareTo(right) <= 0;

    public static bool operator >=(AppVersion left, AppVersion right) => left.CompareTo(right) >= 0;

    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Major}.{Minor}.{Patch}");

    /// <summary>A version has one form, in every culture.</summary>
    public string ToString(string? format, IFormatProvider? formatProvider) => ToString();

    private static int Number(Match match, int group) =>
        int.Parse(match.Groups[group].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture);

    [GeneratedRegex(@"\A(0|[1-9][0-9]{0,5})\.(0|[1-9][0-9]{0,5})\.(0|[1-9][0-9]{0,5})\z", RegexOptions.CultureInvariant)]
    private static partial Regex Form();
}
