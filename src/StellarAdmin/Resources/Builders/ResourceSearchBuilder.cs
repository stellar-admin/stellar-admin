using StellarAdmin.Resources.Options;

namespace StellarAdmin.Resources.Builders;

/// <summary>
///     Configures searching on a resource.
/// </summary>
public sealed class ResourceSearchBuilder
{
    private readonly Action<Action<ResourceSearchOptions>> _configure;

    /// <summary>
    ///     Sets the description of what search matches.
    /// </summary>
    /// <value>
    ///     The description, or <see langword="null" /> for no description. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? Description
    {
        set => _configure(search => search.Description = value);
    }

    /// <summary>
    ///     Sets the placeholder of the search box.
    /// </summary>
    /// <value>
    ///     The placeholder, or <see langword="null" /> to use the default from
    ///     <see cref="ResourceIndexLabelsBuilder.SearchPlaceholder" />. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? Placeholder
    {
        set => _configure(search => search.Placeholder = value);
    }

    internal ResourceSearchBuilder(Action<Action<ResourceSearchOptions>> configure) =>
        _configure = configure;
}
