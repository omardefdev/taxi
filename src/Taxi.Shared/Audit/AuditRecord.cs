using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Taxi.Shared.Audit;

/// <summary>
/// One entry of the audit log, as the module that makes a change describes it. It is checked here, so
/// that a record that the log cannot hold stops the change and not the log. It never has a password, a
/// key, a token or a code: such a field is <see cref="AuditChange.Hidden"/>.
/// </summary>
public sealed partial class AuditRecord
{
    public const int LongestName = 100;
    public const int LongestSubject = 200;

    /// <param name="action"><c>&lt;module&gt;.&lt;entity&gt;.&lt;past verb&gt;</c>, for example <c>identity.role.changed</c>. The module is the one that changes something.</param>
    /// <param name="subjectKind">The kind of the record in snake_case, for example <c>role</c>.</param>
    /// <param name="subjectId">The identifier of the record.</param>
    /// <param name="changes">The changed fields.</param>
    public AuditRecord(string action, string subjectKind, string subjectId, params IReadOnlyList<AuditChange> changes)
    {
        var match = ActionForm().Match(action);
        Module = match.Groups["module"].Value;
        Action = match.Success && action.Length <= LongestName
            ? action
            : throw new ArgumentException($"'{action}' is not an action of the form <module>.<entity>.<past verb>.", nameof(action));
        SubjectKind = NameForm().IsMatch(subjectKind) && subjectKind.Length <= LongestName
            ? subjectKind
            : throw new ArgumentException($"'{subjectKind}' is not a kind of record.", nameof(subjectKind));
        SubjectId = AuditText.IsStorable(subjectId) && subjectId.Length is > 0 and <= LongestSubject
            ? subjectId
            : throw new ArgumentException("The identifier of the record is empty, too long, or no text for the database.", nameof(subjectId));
        if (changes.Select(change => change.Field).Distinct(StringComparer.Ordinal).Count() != changes.Count)
        {
            throw new ArgumentException("A field is there twice.", nameof(changes));
        }

        Changes = changes;
    }

    public string Action { get; }

    /// <summary>The first part of the action, in lower case.</summary>
    public string Module { get; }

    public string SubjectKind { get; }

    public string SubjectId { get; }

    public IReadOnlyList<AuditChange> Changes { get; }

    [GeneratedRegex(@"\A(?<module>[a-z]+)\.[a-z]+(_[a-z]+)*\.[a-z]+(_[a-z]+)*\z", RegexOptions.CultureInvariant)]
    private static partial Regex ActionForm();

    [GeneratedRegex(@"\A[a-z]+(_[a-z]+)*\z", RegexOptions.CultureInvariant)]
    internal static partial Regex NameForm();
}

/// <summary>
/// One field with its values before and after. A field can have no value, one, or several, such as the
/// permissions of a role. It is no record, because it can have a name or a phone number.
/// </summary>
public sealed class AuditChange
{
    [JsonConstructor]
    private AuditChange(string field, AuditValueKind kind, IReadOnlyList<string> before, IReadOnlyList<string> after)
    {
        if (!AuditRecord.NameForm().IsMatch(field) || field.Length > AuditRecord.LongestName)
        {
            throw new ArgumentException($"'{field}' is not the name of a field in snake_case.", nameof(field));
        }

        if (!before.Concat(after).All(AuditText.IsStorable))
        {
            throw new ArgumentException($"A value of '{field}' is no text for the database.");
        }

        if (kind == AuditValueKind.Hidden && before.Count + after.Count > 0)
        {
            throw new ArgumentException($"'{field}' is hidden, so it has no value.");
        }

        (Field, Kind, Before, After) = (field, kind, before, after);
    }

    public string Field { get; }

    public AuditValueKind Kind { get; }

    /// <summary>Empty when there was no value.</summary>
    public IReadOnlyList<string> Before { get; }

    /// <summary>Empty when there is no value now.</summary>
    public IReadOnlyList<string> After { get; }

    /// <summary>A field with one value.</summary>
    public static AuditChange Of(string field, string? before, string? after) =>
        new(field, AuditValueKind.Plain, ListOf(before), ListOf(after));

    /// <summary>A field with several values.</summary>
    public static AuditChange OfList(string field, IReadOnlyList<string> before, IReadOnlyList<string> after) =>
        new(field, AuditValueKind.Plain, before, after);

    /// <summary>A phone number. A reader without <c>perm.identity.contact.view</c> gets it masked (C-14 BR-7).</summary>
    public static AuditChange OfPhone(string field, string? before, string? after) =>
        new(field, AuditValueKind.Phone, ListOf(before), ListOf(after));

    /// <summary>A password, a key, a token or a code. The entry says that it changed, and nothing else.</summary>
    public static AuditChange Hidden(string field) => new(field, AuditValueKind.Hidden, [], []);

    private static string[] ListOf(string? value) => value is null ? [] : [value];
}

/// <summary>How the values of a field may be shown.</summary>
public enum AuditValueKind
{
    Plain,

    /// <summary>A phone number, which some readers get masked.</summary>
    Phone,

    /// <summary>A secret. The entry has no value.</summary>
    Hidden,
}

internal static class AuditText
{
    /// <summary>PostgreSQL keeps no character 0, and half of a pair is no character.</summary>
    public static bool IsStorable(string text)
    {
        for (var index = 0; index < text.Length; index++)
        {
            if (text[index] == '\0' || (char.IsSurrogate(text[index]) && !char.IsSurrogatePair(text, index)))
            {
                return false;
            }

            index += char.IsSurrogate(text[index]) ? 1 : 0;
        }

        return true;
    }
}
