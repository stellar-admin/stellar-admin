namespace StellarAdmin.Resources.Options;

/// <summary>
///     Stores the modal form configuration of a custom action.
/// </summary>
public abstract class ActionFormOptions : ResourceFormOptions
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
    ///     Gets the description shown under the dialog title.
    /// </summary>
    /// <value>
    ///     The description, or <see langword="null" /> when none is set. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? Description { get; internal set; }

    /// <summary>
    ///     Gets the type of the model the action form binds to.
    /// </summary>
    public abstract Type ModelType { get; }

    internal ActionFormOptions() { }

    internal abstract object CreateModel();
}
