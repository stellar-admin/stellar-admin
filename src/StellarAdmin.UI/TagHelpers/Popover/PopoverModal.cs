namespace StellarAdmin.UI;

/// <summary>
///     Specifies how an open popover treats the rest of the page.
/// </summary>
public enum PopoverModal
{
    /// <summary>
    ///     Leaves the rest of the page usable; moving focus out of the popover closes it.
    /// </summary>
    NonModal,

    /// <summary>
    ///     Keeps Tab focus inside the popover while the rest of the page can still scroll and
    ///     receive clicks.
    /// </summary>
    TrapFocus,

    /// <summary>
    ///     Keeps Tab focus inside the popover, locks scrolling, makes the rest of the page inert,
    ///     and lets an outside press only close the popover.
    /// </summary>
    Modal,
}

internal static class PopoverModalExtensions
{
    extension(PopoverModal modal)
    {
        public string GetAttributeText() =>
            modal switch
            {
                PopoverModal.TrapFocus => "trap-focus",
                PopoverModal.Modal => "true",
                _ => "false",
            };
    }
}
