namespace StellarAdmin.UI;

/// <summary>
///     Specifies which edge of a data grid a column or column group stays pinned to during
///     horizontal scrolling.
/// </summary>
[GenerateDataAttributeText]
public enum DataGridColumnFreeze
{
    /// <summary>
    ///     The column scrolls normally with the table.
    /// </summary>
    None,

    /// <summary>
    ///     The column stays pinned to the start edge of the table.
    /// </summary>
    Start,

    /// <summary>
    ///     The column stays pinned to the end edge of the table.
    /// </summary>
    End,
}
