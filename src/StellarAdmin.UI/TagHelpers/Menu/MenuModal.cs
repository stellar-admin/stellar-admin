using StellarAdmin.Generators;

namespace StellarAdmin.UI;

/// <summary>
///     Specifies how an open menu treats the rest of the page.
/// </summary>
[GenerateDataAttributeText]
public enum MenuModal
{
    /// <summary>
    ///     A press outside the menu only closes it, without reaching what it hit.
    /// </summary>
    Pointer,

    /// <summary>
    ///     The page behind the menu can't be scrolled or used, and focus stays in the menu.
    /// </summary>
    [DataAttributeText("true")]
    Modal,

    /// <summary>
    ///     A press outside the menu closes it and reaches what it hit.
    /// </summary>
    [DataAttributeText("false")]
    NonModal,
}
