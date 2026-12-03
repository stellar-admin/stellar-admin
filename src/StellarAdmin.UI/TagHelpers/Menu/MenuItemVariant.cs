namespace StellarAdmin.UI;

/// <summary>
///     The visual style of a menu item.
/// </summary>
[GenerateDataAttributeText]
public enum MenuItemVariant
{
    /// <summary>
    ///     Uses the standard item style.
    /// </summary>
    Default,

    /// <summary>
    ///     Uses a destructive style, for actions such as delete.
    /// </summary>
    Destructive,
}
