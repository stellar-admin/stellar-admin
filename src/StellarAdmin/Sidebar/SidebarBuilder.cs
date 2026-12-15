using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StellarAdmin.Diagnostics;

namespace StellarAdmin.Sidebar;

/// <summary>
///     Configures the sidebar.
/// </summary>
public sealed class SidebarBuilder
{
    private readonly StellarAdminOptions _options;
    private readonly IServiceCollection _services;

    /// <summary>
    ///     Sets a value that indicates whether the groups and the links outside any group are
    ///     sorted by label.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to sort them by label; otherwise, <see langword="false" /> to
    ///     keep the order they're added in. The default is <see langword="false" />.
    /// </value>
    /// <remarks>
    ///     Groups and links with an order come first, sorted by order.
    /// </remarks>
    public bool SortGroupsByLabel
    {
        set => _options.Sidebar.SortGroupsByLabel = value;
    }

    /// <summary>
    ///     Sets a value that indicates whether the items in each group are sorted by label.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to sort them by label; otherwise, <see langword="false" /> to
    ///     keep the order they're added in. The default is <see langword="false" />.
    /// </value>
    /// <remarks>
    ///     Items with an order come first, sorted by order. A group can override this setting.
    /// </remarks>
    public bool SortItemsByLabel
    {
        set => _options.Sidebar.SortItemsByLabel = value;
    }

    internal SidebarBuilder(StellarAdminOptions options, IServiceCollection services)
    {
        _options = options;
        _services = services;
    }

    /// <summary>
    ///     Adds a link to the sidebar.
    /// </summary>
    /// <param name="label">The label of the link.</param>
    /// <param name="target">The destination of the link.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="label" /> or <paramref name="target" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     An empty or white space label, or a target created with an empty or white space value,
    ///     is a configuration problem, and the link is left out.
    /// </remarks>
    public SidebarBuilder AddLink(string label, SidebarLinkTarget target)
    {
        return AddLink(label, target, _ => { });
    }

    /// <summary>
    ///     Adds a link to the sidebar and configures it.
    /// </summary>
    /// <param name="label">The label of the link.</param>
    /// <param name="target">The destination of the link.</param>
    /// <param name="configure">A delegate that configures the link.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="label" />, <paramref name="target" /> or <paramref name="configure" />
    ///     is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     An empty or white space label, or a target created with an empty or white space value,
    ///     is a configuration problem, and the link is left out. An empty or white space group or
    ///     icon is ignored.
    /// </remarks>
    public SidebarBuilder AddLink(
        string label,
        SidebarLinkTarget target,
        Action<SidebarLinkBuilder> configure
    )
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(configure);

        var link = new SidebarLinkOptions(label, target);
        configure(new SidebarLinkBuilder(link));
        if (string.IsNullOrWhiteSpace(label))
        {
            Report(
                ConfigurationProblemKind.InvalidLink,
                "A sidebar link isn't in the sidebar because its label is blank.",
                "Pass a label to `AddLink`."
            );

            return this;
        }

        if (target.Problem is { } problem)
        {
            Report(
                ConfigurationProblemKind.InvalidLink,
                $"`{label}` isn't in the sidebar because {problem.Cause}.",
                problem.Fix
            );

            return this;
        }

        if (link.Group is { } linkGroup && string.IsNullOrWhiteSpace(linkGroup))
        {
            link.Group = null;
            Report(
                ConfigurationProblemKind.InvalidValue,
                $"`{label}` is in the default group because its group is blank.",
                "Set the link's `Group` to the label of a group, or leave it unset."
            );
        }

        if (link.Icon is { } icon && string.IsNullOrWhiteSpace(icon))
        {
            link.Icon = null;
            Report(
                ConfigurationProblemKind.InvalidValue,
                $"`{label}` has no icon because its icon is blank.",
                "Set the link's `Icon` to the name of an icon, or leave it unset."
            );
        }

        link.Position = _options.NextSidebarPosition();
        _options.SidebarLinks.Add(link);

        _services.TryAddEnumerable(
            ServiceDescriptor.Singleton<ISidebarItemsProvider, SidebarLinkItemsProvider>()
        );

        return this;
    }

    /// <summary>
    ///     Configures the sidebar group with a label.
    /// </summary>
    /// <param name="label">The label of the group.</param>
    /// <param name="configure">A delegate that configures the group.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="label" /> or <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     Configuring a group doesn't add it. The group appears when a resource or link is in it.
    /// </remarks>
    public SidebarBuilder ConfigureGroup(string label, Action<SidebarGroupBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(configure);
        if (string.IsNullOrWhiteSpace(label))
        {
            Report(
                ConfigurationProblemKind.InvalidValue,
                "The settings of `ConfigureGroup` apply to no group because its label is blank.",
                "Pass the label of a sidebar group to `ConfigureGroup`."
            );

            return this;
        }

        if (!_options.Sidebar.Groups.TryGetValue(label, out var group))
        {
            group = new SidebarGroupOptions();
            _options.Sidebar.Groups.Add(label, group);
        }

        configure(new SidebarGroupBuilder(group));

        return this;
    }

    private void Report(ConfigurationProblemKind kind, string message, string fix) =>
        _options.Problems.Add(new(kind, message, fix));
}
