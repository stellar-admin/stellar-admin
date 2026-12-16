namespace StellarAdmin.UI;

/// <summary>
///     Specifies how before and after values are laid out inside a diff.
/// </summary>
[GenerateDataAttributeText]
public enum DiffView
{
    /// <summary>
    ///     Shows before and after values side by side in two columns.
    /// </summary>
    Split,

    /// <summary>
    ///     Stacks removed and added values vertically with <c>-</c> and <c>+</c> markers.
    /// </summary>
    Unified,

    /// <summary>
    ///     Flows before and after values inline separated by an arrow.
    /// </summary>
    Inline,
}
