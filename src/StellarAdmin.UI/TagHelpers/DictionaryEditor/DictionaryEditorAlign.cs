using StellarAdmin.Generators;

namespace StellarAdmin.UI;

/// <summary>
///     Specifies how a <c>&lt;sa-dictionary-editor&gt;</c> aligns a value within its column.
/// </summary>
[GenerateDataAttributeText]
public enum DictionaryEditorAlign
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
