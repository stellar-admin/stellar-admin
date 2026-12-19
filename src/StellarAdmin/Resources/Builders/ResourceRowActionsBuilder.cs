using StellarAdmin.Resources.Options;

namespace StellarAdmin.Resources.Builders;

/// <summary>
///     Configures which of the resource's row actions a table or cards data layout shows.
/// </summary>
/// <remarks>
///     A data layout shows an action only when the resource also allows it, so these settings can
///     only turn actions off.
/// </remarks>
public sealed class ResourceRowActionsBuilder
{
    private readonly Action<Action<ResourceRowActionsOptions>> _configure;

    /// <summary>
    ///     Sets a value that indicates whether rows show custom record actions.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to show custom record actions configured for the index;
    ///     otherwise, <see langword="false" />. The default is <see langword="true" />.
    /// </value>
    public bool CustomActions
    {
        set => _configure(actions => actions.CustomActions = value);
    }

    /// <summary>
    ///     Sets a value that indicates whether rows have a delete button.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to show the button when records can be deleted; otherwise,
    ///     <see langword="false" />. The default is <see langword="true" />.
    /// </value>
    public bool Delete
    {
        set => _configure(actions => actions.Delete = value);
    }

    /// <summary>
    ///     Sets a value that indicates whether rows have an edit link or edit button.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to show the link or button when records can be edited;
    ///     otherwise, <see langword="false" />. The default is <see langword="true" />.
    /// </value>
    public bool Edit
    {
        set => _configure(actions => actions.Edit = value);
    }

    /// <summary>
    ///     Sets a value that indicates whether the row actions column stays pinned to the end
    ///     edge of the table while scrolling horizontally.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to freeze the row actions column at the end edge; otherwise,
    ///     <see langword="false" />. The default is <see langword="true" />.
    /// </value>
    public bool Freeze
    {
        set => _configure(actions => actions.Freeze = value);
    }

    /// <summary>
    ///     Sets a value that indicates whether rows have a view link.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to show the link when the resource has a view page; otherwise,
    ///     <see langword="false" />. The default is <see langword="true" />.
    /// </value>
    public bool View
    {
        set => _configure(actions => actions.View = value);
    }

    internal ResourceRowActionsBuilder(Action<Action<ResourceRowActionsOptions>> configure) =>
        _configure = configure;
}
