namespace StellarAdmin.UI;

/// <summary>
///     Holds the CSS classes added to the parts of an input.
/// </summary>
public sealed class InputClassNames : FieldClassNames
{
    /// <summary>
    ///     Gets or sets the CSS classes added to the input element, or to the container of a
    ///     checkbox or radio button.
    /// </summary>
    public string? Control { get; set; }
}
