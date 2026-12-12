using Humanizer;
using StellarAdmin.Diagnostics;

namespace StellarAdmin.Resources.Options;

/// <summary>
///     Stores the shared configuration of a custom action on a resource.
/// </summary>
public abstract class ResourceActionOptions
{
    /// <summary>
    ///     Gets the confirmation dialog configuration, or <see langword="null" /> when the action
    ///     does not ask for confirmation.
    /// </summary>
    public ActionConfirmationOptions? Confirmation { get; internal set; }

    /// <summary>
    ///     Gets a value that indicates whether the action is styled as destructive.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the action is destructive; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    public bool Destructive { get; internal set; }

    /// <summary>
    ///     Gets how the action is displayed in tables and page headers.
    /// </summary>
    /// <value>
    ///     One of the <see cref="ResourceActionDisplay" /> values. The default is
    ///     <see cref="ResourceActionDisplay.Auto" />.
    /// </value>
    public ResourceActionDisplay Display { get; internal set; } = ResourceActionDisplay.Auto;

    /// <summary>
    ///     Gets the modal form configuration, or <see langword="null" /> when the action does not
    ///     collect form input.
    /// </summary>
    public ActionFormOptions? Form { get; internal set; }

    /// <summary>
    ///     Gets the icon name shown on the action trigger.
    /// </summary>
    /// <value>
    ///     The icon name, or <see langword="null" /> when no icon is configured. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? Icon { get; internal set; }

    /// <summary>
    ///     Gets the display label of the action.
    /// </summary>
    /// <value>
    ///     The label. The default is the action's <see cref="Name" /> split into words with
    ///     sentence casing.
    /// </value>
    public string Label
    {
        get =>
            field
            ?? (
                string.IsNullOrWhiteSpace(Name)
                    ? string.Empty
                    : Name.Humanize(LetterCasing.Sentence)
            );
        internal set
        {
            ArgumentNullException.ThrowIfNull(value);
            field = value;
        }
    }

    /// <summary>
    ///     Gets the URL-safe name that identifies the action within the resource.
    /// </summary>
    public string Name { get; }

    internal List<object> AuthorizationMetadata { get; } = [];

    internal ConfigurationSource? Source { get; set; }

    internal ResourceActionOptions(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        Name = name;
    }
}
