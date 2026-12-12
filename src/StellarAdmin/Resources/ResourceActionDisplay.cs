namespace StellarAdmin.Resources;

/// <summary>
///     Specifies whether a custom action renders inline or inside an overflow menu.
/// </summary>
public enum ResourceActionDisplay
{
    /// <summary>
    ///     Renders inside an overflow menu on index rows and cards, and as a visible button in
    ///     page headers.
    /// </summary>
    Auto = 0,

    /// <summary>
    ///     Renders as a visible button wherever the action appears.
    /// </summary>
    Inline = 1,

    /// <summary>
    ///     Renders inside an overflow menu wherever the action appears.
    /// </summary>
    Overflow = 2,
}
