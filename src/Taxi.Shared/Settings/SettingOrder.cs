using Taxi.Shared.Errors;

namespace Taxi.Shared.Settings;

/// <summary>
/// Two settings of which the first is never above the second. The module that declares them declares
/// their order too, and a change that breaks it is refused, whichever of the two it changes.
/// </summary>
public abstract class SettingOrder
{
    private protected SettingOrder(Setting lower, Setting upper)
    {
        Lower = lower;
        Upper = upper;
    }

    /// <summary>The setting that is never above <see cref="Upper"/>.</summary>
    public Setting Lower { get; }

    /// <summary>The setting that is never below <see cref="Lower"/>.</summary>
    public Setting Upper { get; }

    /// <summary>The order of two numbers. The refusal names the limits that their declarations leave.</summary>
    public static SettingOrder Of(Setting<int> lower, Setting<int> upper) =>
        Of(lower, upper, lower.Read(lower.Limits!.Value.From), upper.Read(upper.Limits!.Value.To));

    /// <summary>The order of two values.</summary>
    /// <param name="lower">The setting that is never above the other one.</param>
    /// <param name="upper">The setting that is never below the other one.</param>
    /// <param name="lowest">The smallest value of the lower one, for the message of a refusal.</param>
    /// <param name="highest">The largest value of the upper one, for the message of a refusal.</param>
    public static SettingOrder Of<T>(Setting<T> lower, Setting<T> upper, T lowest, T highest)
        where T : IComparable<T>, IFormattable => new Pair<T>(lower, upper, lowest, highest);

    /// <summary>Why the new value of one setting breaks the order, or null.</summary>
    /// <param name="key">The setting that changes. Another one than the two breaks nothing.</param>
    /// <param name="value">Its new value, which its own declaration accepts.</param>
    /// <param name="current">The value of the other setting in the same scope.</param>
    public abstract FieldError? Check(string key, string value, Func<Setting, string> current);

    private sealed class Pair<T>(Setting<T> lower, Setting<T> upper, T lowest, T highest) : SettingOrder(lower, upper)
        where T : IComparable<T>, IFormattable
    {
        public override FieldError? Check(string key, string value, Func<Setting, string> current)
        {
            if (key == lower.Key)
            {
                var most = upper.Read(current(upper));
                return lower.Read(value).CompareTo(most) > 0 ? FieldError.OutOfRange(lowest, most) : null;
            }

            if (key == upper.Key)
            {
                var least = lower.Read(current(lower));
                return upper.Read(value).CompareTo(least) < 0 ? FieldError.OutOfRange(least, highest) : null;
            }

            return null;
        }
    }
}
