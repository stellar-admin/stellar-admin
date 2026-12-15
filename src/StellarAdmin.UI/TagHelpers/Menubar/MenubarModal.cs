using StellarAdmin.Generators;

namespace StellarAdmin.UI;

/// <summary>
///     Specifies how an open menu in a menubar treats the rest of the page.
/// </summary>
[GenerateDataAttributeText]
public enum MenubarModal
{
    /// <summary>
    ///     A press outside the menu only closes it, without reaching what it hit.
    /// </summary>
    Pointer,

    /// <summary>
    ///     The page behind the menu can't be scrolled or used, except the menubar, which can still
    ///     switch menus.
    /// </summary>
    [DataAttributeText("true")]
    Modal,

    /// <summary>
    ///     A press outside the menu closes it and reaches what it hit.
    /// </summary>
    [DataAttributeText("false")]
    NonModal,
}
