namespace StellarAdmin.Resources.Editors;

/// <summary>
///     Specifies where a lookup select editor shows its create button when creation is enabled.
/// </summary>
public enum LookupSelectCreatePlacement
{
    /// <summary>
    ///     Shows the create button inside the open popup list (footer and empty state).
    /// </summary>
    Popup,

    /// <summary>
    ///     Shows the create button beside the select trigger.
    /// </summary>
    Trigger,

    /// <summary>
    ///     Shows the create button both inside the open popup list and beside the select trigger.
    /// </summary>
    Both,
}
