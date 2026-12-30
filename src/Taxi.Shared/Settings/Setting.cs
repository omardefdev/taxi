using System.Globalization;
using System.Text.RegularExpressions;
using Taxi.Shared.Errors;
using Taxi.Shared.Requests;

namespace Taxi.Shared.Settings;

/// <summary>
/// The declaration of a setting. The module that uses a setting declares it once, as a static
/// field. Key, default and limits equal docs/spec/06-settings.md, and a test compares them.
/// </summary>
public abstract partial class Setting
{
    private protected Setting(string key, bool perPlatform, SettingReceivers sentTo)
    {
        if (!KeyForm().IsMatch(key))
        {
            throw new ArgumentException($"'{key}' is not a key of the form cfg.<area>.<name>.", nameof(key));
        }

        Key = key;
        PerPlatform = perPlatform;
        SentTo = sentTo;
    }

    /// <summary>The key in docs/spec/06-settings.md.</summary>
    public string Key { get; }

    /// <summary>Whether each platform has a value of its own. Otherwise there is one for the whole system.</summary>
    public bool PerPlatform { get; }

    /// <summary>The apps that receive the value. A secret or an internal limit is sent to none.</summary>
    public SettingReceivers SentTo { get; }

    /// <summary>Whether it switches a feature.</summary>
    public bool IsFeatureFlag => Key.StartsWith("cfg.feature.", StringComparison.Ordinal);

    /// <summary>The default in the form in which a value is stored.</summary>
    public abstract string DefaultText { get; }

    /// <summary>The smallest and the largest value, when the type has them.</summary>
    public abstract (string From, string To)? Limits { get; }

    /// <summary>The scopes that can have a value.</summary>
    public IReadOnlyList<SettingScope> Scopes => PerPlatform
        ? [.. Enum.GetValues<AppPlatform>().Select(SettingScope.Of)]
        : [SettingScope.Global];

    /// <summary>The scope in which an app on this platform finds its value.</summary>
    public SettingScope ScopeFor(AppPlatform platform) => PerPlatform ? SettingScope.Of(platform) : SettingScope.Global;

    /// <summary>Why a text is no value of this setting, or null when it is one.</summary>
    public abstract FieldError? Check(string text);

    /// <summary>
    /// A stored text as this version of the server reads it. A list gets the names that must be in it and did not exist when
    /// it was stored. Every other text stays as it is.
    /// </summary>
    public abstract string Complete(string text);

    /// <summary>A whole number with its limits. A name ends in its unit, for example <c>_min</c>.</summary>
    public static Setting<int> Number(
        string key, int defaultValue, int from, int to, SettingReceivers sentTo = SettingReceivers.None) =>
        new(key, defaultValue, new NumberType(from, to), perPlatform: false, sentTo);

    /// <summary>A switch: <c>on</c> or <c>off</c>.</summary>
    public static Setting<bool> Flag(string key, bool defaultValue, SettingReceivers sentTo = SettingReceivers.None) =>
        new(key, defaultValue, new FlagType(), perPlatform: false, sentTo);

    /// <summary>A version of an app, one per platform.</summary>
    public static Setting<AppVersion> VersionPerPlatform(string key, AppVersion defaultValue) =>
        new(key, defaultValue, new VersionType(), perPlatform: true, SettingReceivers.None);

    /// <summary>A phone number in the form E.164, or empty.</summary>
    public static Setting<string> Phone(string key, SettingReceivers sentTo = SettingReceivers.None) =>
        new(key, "", new TextType(PhoneForm(), mayBeEmpty: true), perPlatform: false, sentTo);

    /// <summary>An address that begins with <c>https://</c>, one per platform, or empty.</summary>
    public static Setting<string> WebAddressPerPlatform(string key) =>
        new(key, "", new TextType(WebAddressForm(), mayBeEmpty: true), perPlatform: true, SettingReceivers.None);

    /// <summary>A text that is never empty and always has the form.</summary>
    public static Setting<string> Text(
        string key, string defaultValue, Regex form, SettingReceivers sentTo = SettingReceivers.None) =>
        new(key, defaultValue, new TextType(form, mayBeEmpty: false), perPlatform: false, sentTo);

    /// <summary>
    /// A list of names, with a comma between two of them and nothing else. Its order says nothing.
    /// </summary>
    /// <param name="key">The key of the setting.</param>
    /// <param name="defaultValue">The names while nothing is stored.</param>
    /// <param name="known">Every name that the list may have.</param>
    /// <param name="required">The names that are always there.</param>
    /// <param name="sentTo">The apps that receive it.</param>
    public static Setting<IReadOnlyList<string>> Names(
        string key, IReadOnlyList<string> defaultValue, IReadOnlyList<string> known, IReadOnlyList<string> required,
        SettingReceivers sentTo = SettingReceivers.None) =>
        new(key, defaultValue, new NamesType(known, required), perPlatform: false, sentTo);

    /// <summary>How a type of values is written as text. A value has exactly one text.</summary>
    internal interface IValueType<T>
    {
        (string From, string To)? Limits { get; }

        string Write(T value);

        /// <summary>The value, or the reason why the text is none.</summary>
        FieldError? Read(string text, out T value);

        /// <summary>What a text that an earlier version stored lacks today.</summary>
        string Complete(string text) => text;
    }

    private sealed class NumberType(int from, int to) : IValueType<int>
    {
        public (string From, string To)? Limits => (Write(from), Write(to));

        public string Write(int value) => value.ToString(CultureInfo.InvariantCulture);

        public FieldError? Read(string text, out int value) =>
            !int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value) || Write(value) != text
                ? FieldError.Malformed
                : value < from || value > to ? FieldError.OutOfRange(from, to) : null;
    }

    private sealed class FlagType : IValueType<bool>
    {
        public (string From, string To)? Limits => null;

        public string Write(bool value) => value ? "on" : "off";

        public FieldError? Read(string text, out bool value)
        {
            value = text == "on";
            return value || text == "off" ? null : FieldError.UnknownValue;
        }
    }

    private sealed class VersionType : IValueType<AppVersion>
    {
        public (string From, string To)? Limits => null;

        public string Write(AppVersion value) => value.ToString();

        public FieldError? Read(string text, out AppVersion value)
        {
            var isVersion = AppVersion.TryParse(text, out var version);
            value = version!;
            return isVersion ? null : FieldError.Malformed;
        }
    }

    private sealed class TextType(Regex form, bool mayBeEmpty) : IValueType<string>
    {
        public (string From, string To)? Limits => null;

        public string Write(string value) => value;

        public FieldError? Read(string text, out string value)
        {
            value = text;
            return (mayBeEmpty && text.Length == 0) || form.IsMatch(text) ? null : FieldError.Malformed;
        }
    }

    private sealed class NamesType(IReadOnlyList<string> known, IReadOnlyList<string> required) : IValueType<IReadOnlyList<string>>
    {
        private const char Between = ',';

        public (string From, string To)? Limits => null;

        public string Write(IReadOnlyList<string> value) => string.Join(Between, value);

        public FieldError? Read(string text, out IReadOnlyList<string> value)
        {
            var names = text.Length == 0 ? [] : text.Split(Between);
            value = names;
            return names.Any(name => !known.Contains(name, StringComparer.Ordinal)) ? FieldError.UnknownValue
                : names.Distinct(StringComparer.Ordinal).Count() < names.Length ? FieldError.Malformed
                : required.FirstOrDefault(name => !names.Contains(name, StringComparer.Ordinal)) is { } missing ? Without(missing)
                : null;
        }

        public string Complete(string text)
        {
            var names = text.Split(Between, StringSplitOptions.RemoveEmptyEntries);
            var missing = required.Except(names, StringComparer.Ordinal).ToList();
            return missing.Count == 0 ? text : Write([.. names, .. missing]);
        }

        private static FieldError Without(string name) => new(
            FieldError.Required.Code, new($"يجب أن تبقى {name} في القائمة.", $"{name} must stay in the list."));
    }

    [GeneratedRegex(@"\Acfg\.[a-z]+\.[a-z0-9]+(_[a-z0-9]+)*\z", RegexOptions.CultureInvariant)]
    private static partial Regex KeyForm();

    [GeneratedRegex(@"\A\+[1-9][0-9]{6,14}\z", RegexOptions.CultureInvariant)]
    private static partial Regex PhoneForm();

    [GeneratedRegex(@"\Ahttps://[a-z0-9.-]+(/[^\s""<>\\]{0,1000})?\z", RegexOptions.CultureInvariant)]
    private static partial Regex WebAddressForm();
}

/// <summary>A setting whose value has the type <typeparamref name="T"/>.</summary>
public sealed class Setting<T> : Setting
{
    private readonly IValueType<T> _type;

    internal Setting(string key, T defaultValue, IValueType<T> type, bool perPlatform, SettingReceivers sentTo)
        : base(key, perPlatform, sentTo)
    {
        _type = type;
        Default = defaultValue;
        if (Check(DefaultText) is not null)
        {
            throw new ArgumentException($"The default of {key} is outside its own limits.", nameof(defaultValue));
        }
    }

    /// <summary>The value while nothing is stored.</summary>
    public T Default { get; }

    /// <inheritdoc />
    public override string DefaultText => _type.Write(Default);

    /// <inheritdoc />
    public override (string From, string To)? Limits => _type.Limits;

    /// <inheritdoc />
    public override FieldError? Check(string text) => _type.Read(text, out _);

    /// <inheritdoc />
    public override string Complete(string text) => _type.Complete(text);

    /// <summary>The value of a text that <see cref="Check"/> accepts.</summary>
    public T Read(string text) => _type.Read(text, out var value) is null
        ? value
        : throw new FormatException($"'{Key}' has a text that is no value of it.");
}

/// <summary>The apps that receive a setting.</summary>
[Flags]
public enum SettingReceivers
{
    None = 0,
    Rider = 1,
    Driver = 2,
    BothApps = Rider | Driver,
}
