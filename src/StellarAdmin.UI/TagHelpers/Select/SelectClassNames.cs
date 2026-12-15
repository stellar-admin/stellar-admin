namespace StellarAdmin.UI;

/// <summary>
///     Specifies additional CSS classes for the parts of a select.
/// </summary>
public sealed class SelectClassNames : FieldClassNames
{
    /// <summary>
    ///     Gets or sets additional CSS classes for the select root element.
    /// </summary>
    public string? Control { get; set; }

    /// <summary>
    ///     Gets or sets additional CSS classes for each option item.
    /// </summary>
    public string? Item { get; set; }

    /// <summary>
    ///     Gets or sets additional CSS classes for the popup panel.
    /// </summary>
    public string? Popover { get; set; }

    /// <summary>
    ///     Gets or sets additional CSS classes for the trigger button.
    /// </summary>
    public string? Trigger { get; set; }
}
