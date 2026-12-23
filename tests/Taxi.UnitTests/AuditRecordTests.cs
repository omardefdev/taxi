using Taxi.Shared.Audit;

namespace Taxi.UnitTests;

/// <summary>A record that the log could not hold cannot be made.</summary>
public class AuditRecordTests
{
    [Fact]
    public void A_record_knows_the_module_that_changes_something()
    {
        var record = new AuditRecord("identity.role.changed", "role", "42", AuditChange.OfList("permissions", ["a"], ["a", "b"]));

        Assert.Equal("identity", record.Module);
        Assert.Equal(["a", "b"], Assert.Single(record.Changes).After);
    }

    [Theory]
    [InlineData("identity.role", "role", "42")]
    [InlineData("identity.role.changed.v1", "role", "42")]
    [InlineData("Identity.Role.Changed", "role", "42")]
    [InlineData("identity.role.changed", "", "42")]
    [InlineData("identity.role.changed", "the role", "42")]
    [InlineData("identity.role.changed", "role", "")]
    [InlineData("identity.role.changed", "role", "4\0 2")]
    public void A_record_in_another_form_is_refused(string action, string subjectKind, string subjectId)
    {
        Assert.ThrowsAny<ArgumentException>(() => new AuditRecord(action, subjectKind, subjectId));
    }

    [Fact]
    public void A_name_that_is_too_long_and_a_field_that_is_there_twice_are_refused()
    {
        Assert.ThrowsAny<ArgumentException>(() => new AuditRecord("identity.role.changed", "role", new string('4', 201)));
        Assert.ThrowsAny<ArgumentException>(() => new AuditRecord($"identity.role.{new string('a', 100)}", "role", "42"));
        Assert.ThrowsAny<ArgumentException>(
            () => new AuditRecord("identity.role.changed", "role", "42", AuditChange.Of("name", "a", "b"), AuditChange.Hidden("name")));
    }

    [Fact]
    public void A_value_that_the_database_cannot_keep_is_refused()
    {
        Assert.ThrowsAny<ArgumentException>(() => AuditChange.Of("name", null, "a\0b"));
        Assert.ThrowsAny<ArgumentException>(() => AuditChange.Of("name", null, "a\ud83d"));
        Assert.ThrowsAny<ArgumentException>(() => AuditChange.Of("name", null, "\ude95a"));
        Assert.Equal(["سارة 🚕"], AuditChange.Of("name", null, "سارة 🚕").After);
    }

    [Fact]
    public void A_hidden_field_has_no_value()
    {
        var change = AuditChange.Hidden("password");

        Assert.Equal(AuditValueKind.Hidden, change.Kind);
        Assert.Empty(change.Before.Concat(change.After));
    }
}
