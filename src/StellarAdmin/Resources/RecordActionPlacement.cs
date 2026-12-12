namespace StellarAdmin.Resources;

/// <summary>
///     Specifies the pages on which a record action appears.
/// </summary>
[Flags]
public enum RecordActionPlacement
{
    /// <summary>
    ///     The action is not shown on any page.
    /// </summary>
    None = 0,

    /// <summary>
    ///     The action appears on each row or card of the index page.
    /// </summary>
    Index = 1,

    /// <summary>
    ///     The action appears in the view page header.
    /// </summary>
    View = 2,

    /// <summary>
    ///     The action appears in the edit page header.
    /// </summary>
    Edit = 4,
}
