namespace StellarAdmin.UI;

/// <summary>
///     Specifies how a searchable select filters its items as the user types.
/// </summary>
[GenerateDataAttributeText]
public enum SelectFilter
{
    /// <summary>
    ///     Keeps the items that contain the typed text.
    /// </summary>
    [DataAttributeText("contains")]
    Contains,

    /// <summary>
    ///     Keeps the items that start with the typed text.
    /// </summary>
    [DataAttributeText("startsWith")]
    StartsWith,

    /// <summary>
    ///     The browser doesn't filter the items. The application replaces the list contents itself,
    ///     for example with results from the server.
    /// </summary>
    [DataAttributeText("false")]
    None,
}
