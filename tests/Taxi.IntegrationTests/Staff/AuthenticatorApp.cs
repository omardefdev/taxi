using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;

namespace Taxi.IntegrationTests.Staff;

/// <summary>
/// An authenticator app: RFC 6238 with the values that every app takes when the address names none,
/// SHA-1, 6 digits and 30 seconds. It is written here a second time, so that the tests do not ask the
/// library whether the library is right. The library reads the clock of the computer, and so does this.
/// </summary>
internal sealed class AuthenticatorApp(string secret)
{
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    /// <summary>The secret as bytes.</summary>
    public byte[] Key { get; } = Decode(secret);

    public string Code() => CodeAt(Now);

    /// <summary>A code that is not right now, nor soon, nor a moment ago.</summary>
    public string WrongCode()
    {
        var near = Enumerable.Range(-5, 11).Select(step => CodeAt(Now + step)).ToHashSet();
        return Enumerable.Range(100_000, near.Count + 1)
            .Select(code => code.ToString(CultureInfo.InvariantCulture)).First(code => !near.Contains(code));
    }

    private static long Now => TimeProvider.System.GetUtcNow().ToUnixTimeSeconds() / 30;

    private string CodeAt(long step)
    {
        var counter = new byte[sizeof(long)];
        BinaryPrimitives.WriteInt64BigEndian(counter, step);
#pragma warning disable CA5350 // The apps use SHA-1 for this, and it is safe here.
        var hash = HMACSHA1.HashData(Key, counter);
#pragma warning restore CA5350
        var number = BinaryPrimitives.ReadInt32BigEndian(hash.AsSpan(hash[^1] & 15)) & 0x7FFF_FFFF;
        return (number % 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
    }

    private static byte[] Decode(string secret)
    {
        var bytes = new List<byte>();
        var (held, bits) = (0, 0);
        foreach (var sign in secret.Where(sign => sign != ' '))
        {
            var value = Alphabet.IndexOf(sign, StringComparison.Ordinal);
            Assert.InRange(value, 0, 31);
            (held, bits) = (((held << 5) | value) & 0xFFFF, bits + 5);
            if (bits >= 8)
            {
                bits -= 8;
                bytes.Add((byte)(held >> bits));
            }
        }

        return [.. bytes];
    }
}

/// <summary>A staff member who has finished the setup, with everything that only this person knows.</summary>
internal sealed class Person
{
    public required Guid Id { get; init; }

    public required string UserName { get; init; }

    public required string Password { get; init; }

    public required AuthenticatorApp App { get; init; }

    public required IReadOnlyList<string> RecoveryCodes { get; init; }
}
