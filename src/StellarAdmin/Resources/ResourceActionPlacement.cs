namespace StellarAdmin.Resources;

/// <summary>
///     Specifies the pages on which a resource-level action appears.
/// </summary>
[Flags]
public enum ResourceActionPlacement
{
    /// <summary>
    ///     The action is not shown on any page.
    /// </summary>
    None = 0,

    /// <summary>
    ///     The action appears in the index page header.
    /// </summary>
    Index = 1,

    /// <summary>
    ///     The action appears in the create page header.
    /// </summary>
    Create = 2,

    /// <summary>
    ///     The action appears in the view page header.
    /// </summary>
    View = 4,

    /// <summary>
    ///     The action appears in the edit page header.
    /// </summary>
    Edit = 8,
}
