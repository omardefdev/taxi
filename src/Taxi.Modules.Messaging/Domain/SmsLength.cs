using System.Collections.Frozen;

namespace Taxi.Modules.Messaging.Domain;

/// <summary>
/// How many SMS a text needs. The small alphabet of the SMS has 160 signs in one message, and 153 in each of
/// several. One sign outside it, such as an Arabic letter, makes it 70 and 67 for the whole text.
/// </summary>
internal static class SmsLength
{
    private static readonly FrozenSet<char> Small =
        ("@£$¥èéùìòÇ\nØø\rÅåΔ_ΦΓΛΩΠΨΣΘΞÆæßÉ !\"#¤%&'()*+,-./0123456789:;<=>?¡ABCDEFGHIJKLMNOPQRSTUVWXYZÄÖÑÜ§¿"
            + "abcdefghijklmnopqrstuvwxyzäöñüà").ToFrozenSet();

    /// <summary>They are in the small alphabet too, and take the place of two signs.</summary>
    private static readonly FrozenSet<char> Double = "^{}\\[~]|€".ToFrozenSet();

    public static int Of(string text)
    {
        var isSmall = text.All(sign => Small.Contains(sign) || Double.Contains(sign));
        return isSmall
            ? Count(text.Length + text.Count(Double.Contains), one: 160, each: 153)
            : Count(text.Length, one: 70, each: 67);
    }

    private static int Count(int signs, int one, int each) => signs <= one ? 1 : (signs + each - 1) / each;
}
