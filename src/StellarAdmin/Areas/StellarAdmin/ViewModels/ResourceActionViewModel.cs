using StellarAdmin.Resources;

namespace StellarAdmin.Areas.StellarAdmin.ViewModels;

/// <summary>
///     Represents a custom action rendered on a resource page or record row.
/// </summary>
public sealed class ResourceActionViewModel
{
    /// <summary>
    ///     Gets the confirmation dialog settings, or <see langword="null" /> when the action does
    ///     not ask for confirmation.
    /// </summary>
    public ResourceActionConfirmationViewModel? Confirmation { get; }

    /// <summary>
    ///     Gets a value that indicates whether the action is styled as destructive.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the action is destructive; otherwise,
    ///     <see langword="false" />.
    /// </value>
    public bool Destructive { get; }

    /// <summary>
    ///     Gets how the action is displayed in tables and page headers.
    /// </summary>
    public ResourceActionDisplay Display { get; }

    /// <summary>
    ///     Gets a value that indicates whether the action opens a modal form before executing.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the action collects form input; otherwise,
    ///     <see langword="false" />.
    /// </value>
    public bool HasForm { get; }

    /// <summary>
    ///     Gets the icon name shown on the action trigger, or <see langword="null" /> when no icon
    ///     is configured.
    /// </summary>
    public string? Icon { get; }

    /// <summary>
    ///     Gets the display label of the action.
    /// </summary>
    public string Label { get; }

    /// <summary>
    ///     Gets the URL-safe name that identifies the action within the resource.
    /// </summary>
    public string Name { get; }

    /// <summary>
    ///     Gets the endpoint URL that loads the action's modal form or executes the action.
    /// </summary>
    public string Url { get; }

    internal ResourceActionViewModel(
        string name,
        string label,
        string? icon,
        bool destructive,
        ResourceActionDisplay display,
        string url,
        bool hasForm,
        ResourceActionConfirmationViewModel? confirmation
    )
    {
        Name = name;
        Label = label;
        Icon = icon;
        Destructive = destructive;
        Display = display;
        Url = url;
        HasForm = hasForm;
        Confirmation = confirmation;
    }
}
