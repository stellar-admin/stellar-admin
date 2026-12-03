namespace StellarAdmin.UI;

/// <summary>
///     Specifies when moving between tabs with the arrow keys selects a tab.
/// </summary>
[GenerateDataAttributeText]
public enum TabsActivation
{
    /// <summary>
    ///     The arrow keys select the tab they move to.
    /// </summary>
    Automatic,

    /// <summary>
    ///     The arrow keys only move focus; Enter or Space selects the focused tab.
    /// </summary>
    Manual,
}
