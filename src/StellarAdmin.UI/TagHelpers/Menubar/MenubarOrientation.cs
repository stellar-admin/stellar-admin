namespace StellarAdmin.UI;

/// <summary>
///     Specifies which way a menubar lays out its menus and which arrow keys move between them.
/// </summary>
[GenerateDataAttributeText]
public enum MenubarOrientation
{
    /// <summary>
    ///     The menus sit in a row, Left and Right move between them, and they open below the bar.
    /// </summary>
    Horizontal,

    /// <summary>
    ///     The menus sit in a column, Up and Down move between them, and they open beside the bar.
    /// </summary>
    Vertical,
}
