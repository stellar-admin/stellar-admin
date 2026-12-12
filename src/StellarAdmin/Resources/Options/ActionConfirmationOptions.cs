namespace StellarAdmin.Resources.Options;

/// <summary>
///     Stores the confirmation dialog configuration of a custom action.
/// </summary>
public sealed class ActionConfirmationOptions
{
    /// <summary>
    ///     Gets the label of the cancel button.
    /// </summary>
    /// <value>
    ///     The label, or <see langword="null" /> to use the default cancel label. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? CancelLabel { get; internal set; }

    /// <summary>
    ///     Gets the label of the button that confirms the action.
    /// </summary>
    /// <value>
    ///     The label, or <see langword="null" /> to use the action's label. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? ConfirmLabel { get; internal set; }

    /// <summary>
    ///     Gets the confirmation message.
    /// </summary>
    /// <value>
    ///     The message, or <see langword="null" /> to use the default confirmation message. The
    ///     default is <see langword="null" />.
    /// </value>
    public string? Message { get; internal set; }

    /// <summary>
    ///     Gets the confirmation dialog title.
    /// </summary>
    /// <value>
    ///     The title, or <see langword="null" /> to use the action's label. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? Title { get; internal set; }

    internal ActionConfirmationOptions() { }
}
