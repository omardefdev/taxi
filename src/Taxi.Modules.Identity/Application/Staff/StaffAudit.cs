using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Audit;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Application.Staff;

/// <summary>The names of what the module writes into the audit log about staff (PLAN-06 section 3.7).</summary>
internal static class StaffAudit
{
    public const string AccountCreated = "identity.staff_account.created";
    public const string AccountChanged = "identity.staff_account.changed";
    public const string AccountDisabled = "identity.staff_account.disabled";
    public const string AccountEnabled = "identity.staff_account.enabled";
    public const string RoleCreated = "identity.role.created";
    public const string RoleChanged = "identity.role.changed";
    public const string RoleDeleted = "identity.role.deleted";
    public const string SetupLinkCreated = "identity.setup_link.created";
    public const string PasswordReset = "identity.password.reset";
    public const string PasswordSet = "identity.password.set";
    public const string SecondStepReset = "identity.second_step.reset";
    public const string SecondStepSet = "identity.second_step.set_up";
    public const string SignedIn = "identity.staff.signed_in";
    public const string SignInFailed = "identity.staff.sign_in_failed";
    public const string SignedOut = "identity.staff.signed_out";

    /// <summary>The kinds of the records that the entries are about.</summary>
    public const string Account = "staff_account";
    public const string Role = "role";

    /// <summary>The subject of a failed sign-in with a user name that nobody has. What was typed is not kept.</summary>
    public const string UnknownAccount = "unknown";

    public static AuditRecord Of(string action, Guid accountId, params IReadOnlyList<AuditChange> changes) =>
        new(action, Account, accountId.ToString(), changes);

    public static AuditRecord Of(string action, StaffRole role, params IReadOnlyList<AuditChange> changes) =>
        new(action, Role, role.Id.ToString(), changes);

    /// <summary>The owner of an account chose another language.</summary>
    public static AuditRecord OfLanguage(StaffAccount account, Language language) => Of(
        AccountChanged, account.Id, AuditChange.Of("language", Languages.CodeOf(account.Language), Languages.CodeOf(language)));

    /// <summary>The names of roles, as an entry shows them.</summary>
    public static IReadOnlyList<string> NamesOf(IEnumerable<StaffRole> roles) =>
        [.. roles.Select(role => role.NameEnglish).Order(StringComparer.Ordinal)];
}
