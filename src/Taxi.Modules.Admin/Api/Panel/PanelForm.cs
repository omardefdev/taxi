using Taxi.Shared.Errors;

namespace Taxi.Modules.Admin.Api.Panel;

/// <summary>
/// The page of one record: its form (view <c>RecordForm</c>), its values as a text (view <c>Record</c>), or
/// the question before its deletion (view <c>RecordDelete</c>).
/// </summary>
internal sealed record PanelForm
{
    /// <summary>The field with the version of the record.</summary>
    public const string Version = "rowVersion";

    /// <summary>The field with the flag, and the filter for it.</summary>
    public const string Active = "active";

    public required PanelText Title { get; init; }

    /// <summary>The address of this page with a <c>GET</c>, for the language switch. An action cannot be opened.</summary>
    public required string Address { get; init; }

    /// <summary>The list that the record belongs to.</summary>
    public required string ListAddress { get; init; }

    public required PanelText ListTitle { get; init; }

    public required IReadOnlyList<PanelField> Fields { get; init; }

    /// <summary>The version of the record that the page shows, or null for a new one. A save names it.</summary>
    public long? RowVersion { get; init; }

    /// <summary>What the server refused, or null.</summary>
    public PanelRefusal? Refusal { get; init; }

    /// <summary>The page that asks before a deletion, or null for a new record.</summary>
    public string? DeleteAddress { get; init; }

    /// <summary>Where a refused deletion can switch the record off instead, or null.</summary>
    public PanelSwitch? SwitchOff { get; init; }

    /// <summary>The map above the fields, or null.</summary>
    public PanelMap? Map { get; init; }
}

/// <summary>The words of a refusal above a form.</summary>
/// <param name="Title">What happened.</param>
/// <param name="Detail">What the person can do.</param>
/// <param name="Vehicles">How many vehicles stand in the way, or null.</param>
/// <param name="IsUsedElsewhere">Whether a part of the system uses the record that does not say what it is.</param>
/// <param name="Reason">A sentence with what stands in the way, or null.</param>
internal sealed record PanelRefusal(string Title, string Detail, int? Vehicles = null, bool IsUsedElsewhere = false, string? Reason = null);

/// <summary>The button that changes the flag <c>active</c> alone (view <c>_Switch</c>).</summary>
/// <param name="Address">The action.</param>
/// <param name="IsActive">What the flag is now.</param>
/// <param name="RowVersion">The version of the record that the page shows.</param>
/// <param name="DescribedBy">The part of the page with the name of the record, for a screen reader, or null.</param>
internal sealed record PanelSwitch(string Address, bool IsActive, long RowVersion, string? DescribedBy = null)
{
    /// <summary>What the button sends.</summary>
    public string Next => IsActive ? "off" : PanelField.On;

    public PanelText Text => IsActive ? PanelText.SwitchOff : PanelText.SwitchOn;
}

/// <summary>The flag of a record in a row of a list (view <c>_State</c>).</summary>
/// <param name="IsActive">What it is now.</param>
/// <param name="Switch">The button that changes it, or null for who may only see.</param>
internal sealed record PanelState(bool IsActive, PanelSwitch? Switch)
{
    /// <summary>The style of the panel gives each state its look.</summary>
    public string Mark => IsActive ? "active" : "inactive";
}
