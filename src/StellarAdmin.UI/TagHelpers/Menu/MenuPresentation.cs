namespace StellarAdmin.UI;

/// <summary>
///     Specifies how a menu presents its panel.
/// </summary>
[GenerateDataAttributeText]
public enum MenuPresentation
{
    /// <summary>
    ///     A panel beside its trigger.
    /// </summary>
    Popover,

    /// <summary>
    ///     A sheet that slides up from the bottom of the screen, where submenus open in its place.
    /// </summary>
    Sheet,

    /// <summary>
    ///     A sheet on small touch screens, and a panel beside its trigger elsewhere.
    /// </summary>
    Auto,
}
