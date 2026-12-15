using StellarAdmin.Generators;

namespace StellarAdmin.UI;

/// <summary>
///     Specifies how an open select treats the rest of the page.
/// </summary>
[GenerateDataAttributeText]
public enum SelectModal
{
    /// <summary>
    ///     A press outside the select only closes it, without reaching what it hit.
    /// </summary>
    Pointer,

    /// <summary>
    ///     The page behind the select can't be scrolled or used, and focus stays in the select.
    /// </summary>
    [DataAttributeText("true")]
    Modal,

    /// <summary>
    ///     A press outside the select closes it and reaches what it hit.
    /// </summary>
    [DataAttributeText("false")]
    NonModal,
}
