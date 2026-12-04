namespace StellarAdmin.UI;

/// <summary>
///     Specifies how a popover presents its panel.
/// </summary>
[GenerateDataAttributeText]
public enum PopoverPresentation
{
    /// <summary>
    ///     A floating panel beside its trigger.
    /// </summary>
    Popover,

    /// <summary>
    ///     A sheet that slides up from the bottom of the screen and can be swiped away.
    /// </summary>
    Sheet,

    /// <summary>
    ///     A sheet on small touch screens, and a floating panel beside its trigger elsewhere.
    /// </summary>
    Auto,
}
