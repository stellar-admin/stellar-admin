namespace StellarAdmin.Resources.Editors;

/// <summary>
///     Stores additional CSS classes for the parts of a lookup select editor.
/// </summary>
public sealed class LookupSelectEditorClassNames : EditorClassNames
{
    /// <summary>
    ///     Gets or sets additional CSS classes for each option.
    /// </summary>
    public string? Item { get; set; }

    /// <summary>
    ///     Gets or sets additional CSS classes for each item's media.
    /// </summary>
    public string? Media { get; set; }

    /// <summary>
    ///     Gets or sets additional CSS classes for the popup list panel.
    /// </summary>
    public string? Popover { get; set; }

    /// <summary>
    ///     Gets or sets additional CSS classes for the button that opens the popup.
    /// </summary>
    public string? Trigger { get; set; }
}
