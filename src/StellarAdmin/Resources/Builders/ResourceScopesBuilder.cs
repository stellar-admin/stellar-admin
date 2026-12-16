using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Resources.Builders;

/// <summary>
///     Configures the scopes of a resource or its index page.
/// </summary>
/// <typeparam name="TResource">The type of the resource.</typeparam>
public sealed class ResourceScopesBuilder<TResource> : ResourceScopesBuilderBase<TResource>
{
    internal ResourceScopesBuilder(IServiceCollection services)
        : base(services) { }

    internal ResourceScopesBuilder(
        IServiceCollection services,
        Func<ResourceOptions<TResource>, ResourceScopesOptions?> getScopes,
        Action<ResourceOptions<TResource>, ResourceScopesOptions> setScopes
    )
        : base(services, getScopes, setScopes) { }

    /// <summary>
    ///     Adds a scope.
    /// </summary>
    /// <param name="id">
    ///     The identifier passed to the data source when the scope is selected.
    /// </param>
    /// <param name="title">The label of the scope.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <remarks>
    ///     Each scope needs a unique identifier, ignoring case. An empty or white space identifier
    ///     or title, or a repeated identifier, is a configuration problem, and the scope is left
    ///     out.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="id" /> or <paramref name="title" /> is <see langword="null" />.
    /// </exception>
    public ResourceScopesBuilder<TResource> Add(string id, string title) =>
        AddScopeInternal(id, title, null);

    /// <summary>
    ///     Adds and configures a scope.
    /// </summary>
    /// <param name="id">
    ///     The identifier passed to the data source when the scope is selected.
    /// </param>
    /// <param name="title">The label of the scope.</param>
    /// <param name="configure">A delegate that configures the scope.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <remarks>
    ///     Each scope needs a unique identifier, ignoring case. An empty or white space identifier
    ///     or title, or a repeated identifier, is a configuration problem, and the scope is left
    ///     out.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="id" />, <paramref name="title" /> or <paramref name="configure" /> is
    ///     <see langword="null" />.
    /// </exception>
    public ResourceScopesBuilder<TResource> Add(
        string id,
        string title,
        Action<ResourceScopeBuilder> configure
    )
    {
        ArgumentNullException.ThrowIfNull(configure);

        return AddScopeInternal(id, title, configure);
    }

    private ResourceScopesBuilder<TResource> AddScopeInternal(
        string id,
        string title,
        Action<ResourceScopeBuilder>? configure
    )
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(title);

        AddScope(new ResourceScopeOptions { Id = id, Title = title }, configure);

        return this;
    }
}
