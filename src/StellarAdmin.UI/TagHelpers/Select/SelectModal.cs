namespace StellarAdmin.UI;

/// <summary>
///     Specifies how an open select treats the rest of the page.
/// </summary>
public enum SelectModal
{
    /// <summary>
    ///     A press outside the select only closes it, without reaching what it hit.
    /// </summary>
    Pointer,

    /// <summary>
    ///     The page behind the select can't be scrolled or used, and focus stays in the select.
    /// </summary>
    Modal,

    /// <summary>
    ///     A press outside the select closes it and reaches what it hit.
    /// </summary>
    NonModal,
}

internal static class SelectModalExtensions
{
    extension(SelectModal modal)
    {
        public string GetAttributeText() =>
            modal switch
            {
                SelectModal.Modal => "true",
                SelectModal.NonModal => "false",
                _ => "pointer",
            };
    }
}
