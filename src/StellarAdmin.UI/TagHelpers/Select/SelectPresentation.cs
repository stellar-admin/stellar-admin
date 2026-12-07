namespace StellarAdmin.UI;

/// <summary>
///     Specifies how a select presents its list.
/// </summary>
[GenerateDataAttributeText]
public enum SelectPresentation
{
    /// <summary>
    ///     A popup panel beside its trigger.
    /// </summary>
    Popover,

    /// <summary>
    ///     A bottom sheet that slides up from the bottom of the screen.
    /// </summary>
    Sheet,

    /// <summary>
    ///     A bottom sheet on small touch screens, and a popup panel beside its trigger elsewhere.
    /// </summary>
    Auto,
}
