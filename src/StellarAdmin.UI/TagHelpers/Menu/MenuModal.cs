namespace StellarAdmin.UI;

/// <summary>
///     Specifies how an open menu treats the rest of the page.
/// </summary>
public enum MenuModal
{
    /// <summary>
    ///     A press outside the menu only closes it, without reaching what it hit.
    /// </summary>
    Pointer,

    /// <summary>
    ///     The page behind the menu can't be scrolled or used, and focus stays in the menu.
    /// </summary>
    Modal,

    /// <summary>
    ///     A press outside the menu closes it and reaches what it hit.
    /// </summary>
    NonModal,
}

internal static class MenuModalExtensions
{
    extension(MenuModal modal)
    {
        public string GetAttributeText() =>
            modal switch
            {
                MenuModal.Modal => "true",
                MenuModal.NonModal => "false",
                _ => "pointer",
            };
    }
}
