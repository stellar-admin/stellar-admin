using StellarAdmin.Generators;

namespace StellarAdmin.UI;

/// <summary>
///     Specifies how a <c>&lt;sa-repeater&gt;</c> arranges its items.
/// </summary>
[GenerateDataAttributeText]
public enum RepeaterLayout
{
    /// <summary>
    ///     Renders each item as a table row with column headers defined by
    ///     <c>&lt;sa-repeater-column&gt;</c>.
    /// </summary>
    Table,

    /// <summary>
    ///     Renders each item in its own card with a header bar and a standalone add button below.
    /// </summary>
    Cards,

    /// <summary>
    ///     Renders items inside a single bordered box separated by dividers with an attached add
    ///     row at the bottom.
    /// </summary>
    Stacked,
}
