using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Taxi.Modules.Trips.Application;

namespace Taxi.IntegrationTests.Trips;

/// <summary>The digits of the next trip codes, as a test chooses them. What it does not choose is random, as on a server.</summary>
internal sealed class ChosenDigits : ICodeDigits
{
    private readonly ConcurrentQueue<string> _next = new();
    private int _draws;

    /// <summary>So many codes were drawn, also the ones that were taken already.</summary>
    public int Draws => _draws;

    public void Next(params string[] codes)
    {
        foreach (var code in codes)
        {
            _next.Enqueue(code);
        }
    }

    public string Draw(int length)
    {
        Interlocked.Increment(ref _draws);
        return _next.TryDequeue(out var chosen) ? chosen : RandomNumberGenerator.GetString("0123456789", length);
    }

    /// <summary>A code of the same length that is another one.</summary>
    public static string OtherThan(string code) => (char)('0' + ((code[0] - '0' + 1) % 10)) + code[1..];

    /// <summary>
    /// Whether a text says a code. A few digits stand by chance in an identifier, in an amount and in the fraction of a
    /// second, so only a whole word counts. It may end a sentence.
    /// </summary>
    public static bool Says(string text, string code) => Regex.IsMatch(text, PatternOf(code));

    /// <summary>The same as a pattern, which .NET and PostgreSQL read alike.</summary>
    public static string PatternOf(string code) => $@"(?<![0-9A-Za-z-]|[0-9][.]){code}(?![0-9A-Za-z-]|[.][0-9])";
}
