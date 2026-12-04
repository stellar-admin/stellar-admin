namespace StellarAdmin.UI;

/// <summary>
///     Specifies whether a tooltip names its trigger or describes it for screen readers.
/// </summary>
[GenerateDataAttributeText]
public enum TooltipType
{
    /// <summary>
    ///     Provides the accessible name for a trigger that has no name of its own, such as an
    ///     icon-only button.
    /// </summary>
    Label,

    /// <summary>
    ///     Adds a supplemental description to a trigger that already has an accessible name.
    /// </summary>
    Description,
}
