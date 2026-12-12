using StellarAdmin.Resources.Options;

namespace StellarAdmin.Resources.Builders;

/// <summary>
///     Configures the confirmation dialog of a custom action.
/// </summary>
public sealed class ActionConfirmationBuilder
{
    private readonly Action<Action<ActionConfirmationOptions>> _configure;

    /// <summary>
    ///     Sets the cancel button label.
    /// </summary>
    /// <value>
    ///     The label, or <see langword="null" /> to use the default cancel label. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? CancelLabel
    {
        set => _configure(options => options.CancelLabel = value);
    }

    /// <summary>
    ///     Sets the confirm button label.
    /// </summary>
    /// <value>
    ///     The label, or <see langword="null" /> to use the action's label. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? ConfirmLabel
    {
        set => _configure(options => options.ConfirmLabel = value);
    }

    /// <summary>
    ///     Sets the confirmation message.
    /// </summary>
    /// <value>
    ///     The message, or <see langword="null" /> to use the default confirmation message. The
    ///     default is <see langword="null" />.
    /// </value>
    public string? Message
    {
        set => _configure(options => options.Message = value);
    }

    /// <summary>
    ///     Sets the confirmation dialog title.
    /// </summary>
    /// <value>
    ///     The title, or <see langword="null" /> to use the action's label. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? Title
    {
        set => _configure(options => options.Title = value);
    }

    internal ActionConfirmationBuilder(Action<Action<ActionConfirmationOptions>> configure) =>
        _configure = configure;
}
