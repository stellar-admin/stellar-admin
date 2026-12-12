namespace StellarAdmin.Areas.StellarAdmin.ViewModels;

/// <summary>
///     Represents the confirmation dialog settings of a custom action.
/// </summary>
public sealed class ResourceActionConfirmationViewModel
{
    /// <summary>
    ///     Gets the label of the cancel button.
    /// </summary>
    public string CancelLabel { get; }

    /// <summary>
    ///     Gets the label of the button that confirms the action.
    /// </summary>
    public string ConfirmLabel { get; }

    /// <summary>
    ///     Gets the confirmation message shown in the dialog.
    /// </summary>
    public string Message { get; }

    /// <summary>
    ///     Gets the title of the confirmation dialog.
    /// </summary>
    public string Title { get; }

    internal ResourceActionConfirmationViewModel(
        string title,
        string message,
        string confirmLabel,
        string cancelLabel
    )
    {
        Title = title;
        Message = message;
        ConfirmLabel = confirmLabel;
        CancelLabel = cancelLabel;
    }
}
