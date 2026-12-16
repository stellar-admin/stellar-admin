using StellarAdmin.Resources.Options;

namespace StellarAdmin.Resources.Builders;

/// <summary>
///     Configures a single scope on a resource.
/// </summary>
public sealed class ResourceScopeBuilder
{
    private readonly Action<Action<ResourceScopeOptions>> _configure;

    /// <summary>
    ///     Sets the description of the scope.
    /// </summary>
    /// <value>
    ///     The description, or <see langword="null" /> for no description. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? Description
    {
        set => _configure(scope => scope.Description = value);
    }

    internal ResourceScopeBuilder(Action<Action<ResourceScopeOptions>> configure) =>
        _configure = configure;
}
