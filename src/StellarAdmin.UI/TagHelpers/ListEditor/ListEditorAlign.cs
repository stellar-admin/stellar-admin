using StellarAdmin.Generators;

namespace StellarAdmin.UI;

/// <summary>
///     Specifies how a <c>&lt;sa-list-editor&gt;</c> aligns an item within its column.
/// </summary>
[GenerateDataAttributeText]
public enum ListEditorAlign
{
    /// <summary>
    ///     Aligned to the start, as text usually is.
    /// </summary>
    [DataAttributeText("")]
    Start,

    /// <summary>
    ///     Aligned to the end, so that the digits of numbers line up.
    /// </summary>
    End,
}
