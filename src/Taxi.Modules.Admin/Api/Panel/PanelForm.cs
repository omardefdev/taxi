using Taxi.Shared.Errors;

namespace Taxi.Modules.Admin.Api.Panel;

/// <summary>
/// The page of one record: its form (view <c>RecordForm</c>), its values as a text (view <c>Record</c>), the
/// question before its deletion (view <c>RecordDelete</c>), or the one before a step to another state (view
/// <c>RecordStep</c>).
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

    /// <summary>The tables under the record.</summary>
    public IReadOnlyList<PanelTable> Tables { get; init; } = [];

    /// <summary>Where else the page leads to.</summary>
    public IReadOnlyList<PanelLink> Links { get; init; } = [];

    /// <summary>
    /// Before a step: the record as a text, where the fields are what the step needs to know. Above a form: what the
    /// person knows to fill it in, and does not change there.
    /// </summary>
    public IReadOnlyList<PanelField> Shown { get; init; } = [];

    /// <summary>Before a step: what the person agrees to.</summary>
    public PanelText Question { get; init; }

    /// <summary>Before a step: the words of the button.</summary>
    public PanelText Button { get; init; }
}

/// <summary>A link under a record.</summary>
/// <param name="Address">Where it leads.</param>
/// <param name="Text">Its words.</param>
internal sealed record PanelLink(string Address, PanelText Text);

/// <summary>A small table that belongs to a record (view <c>_Table</c>). Its cells are numbers, amounts and words of the page.</summary>
/// <param name="Title">What it is.</param>
/// <param name="Note">What a reader has to know before it, in the language of the page, or null.</param>
/// <param name="Head">The words above the columns, in the language of the page.</param>
/// <param name="Rows">Its rows. The first cell of each one says what the others are about.</param>
internal sealed record PanelTable(PanelText Title, string? Note, IReadOnlyList<string> Head, IReadOnlyList<IReadOnlyList<string>> Rows);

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
