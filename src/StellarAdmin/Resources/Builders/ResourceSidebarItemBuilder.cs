using StellarAdmin.Resources.Options;

namespace StellarAdmin.Resources.Builders;

/// <summary>
///     Configures a resource's sidebar item.
/// </summary>
public sealed class ResourceSidebarItemBuilder
{
    private readonly Action<Action<ResourceSidebarItemOptions>> _configure;

    /// <summary>
    ///     Sets the label of the sidebar group the item appears in.
    /// </summary>
    /// <value>
    ///     The group label. The default is "Resources".
    /// </value>
    /// <remarks>
    ///     The label can't be empty or whitespace.
    /// </remarks>
    public string Group
    {
        set => _configure(item => item.Group = value);
    }

    /// <summary>
    ///     Sets the icon shown before the item's label.
    /// </summary>
    /// <value>
    ///     The name of the icon, or <see langword="null" /> for none. The default is
    ///     <see langword="null" />.
    /// </value>
    /// <remarks>
    ///     The name can't be empty or whitespace.
    /// </remarks>
    public string? Icon
    {
        set => _configure(item => item.Icon = value);
    }

    /// <summary>
    ///     Sets the label of the item.
    /// </summary>
    /// <value>
    ///     The label, or <see langword="null" /> to use the resource's plural label. The default is
    ///     <see langword="null" />.
    /// </value>
    /// <remarks>
    ///     The label can't be empty or whitespace.
    /// </remarks>
    public string? Label
    {
        set => _configure(item => item.Label = value);
    }

    /// <summary>
    ///     Sets the position of the item within its group.
    /// </summary>
    /// <value>
    ///     The position, where lower values come first, or <see langword="null" /> to come after
    ///     the items with a position, in the order they're added. The default is
    ///     <see langword="null" />.
    /// </value>
    public int? Order
    {
        set => _configure(item => item.Order = value);
    }

    /// <summary>
    ///     Sets a value that indicates whether the item appears in the sidebar.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the item appears in the sidebar; otherwise,
    ///     <see langword="false" />. The default is <see langword="true" />.
    /// </value>
    /// <remarks>
    ///     Hiding the item doesn't disable the resource's pages.
    /// </remarks>
    public bool Visible
    {
        set => _configure(item => item.Visible = value);
    }

    internal ResourceSidebarItemBuilder(Action<Action<ResourceSidebarItemOptions>> configure) =>
        _configure = configure;
}
