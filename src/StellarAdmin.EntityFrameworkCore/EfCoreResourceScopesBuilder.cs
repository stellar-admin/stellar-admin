using System.Linq.Expressions;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.Resources.Builders;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.EntityFrameworkCore;

/// <summary>
///     Configures the scopes of a resource or its index page for EF Core.
/// </summary>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
public sealed class EfCoreResourceScopesBuilder<TEntity> : ResourceScopesBuilderBase<TEntity>
    where TEntity : class
{
    internal EfCoreResourceScopesBuilder(IServiceCollection services)
        : base(services) { }

    internal EfCoreResourceScopesBuilder(
        IServiceCollection services,
        Func<ResourceOptions<TEntity>, ResourceScopesOptions?> getScopes,
        Action<ResourceOptions<TEntity>, ResourceScopesOptions> setScopes
    )
        : base(services, getScopes, setScopes) { }

    /// <summary>
    ///     Adds a scope that shows every record.
    /// </summary>
    /// <param name="id">The identifier of the scope.</param>
    /// <param name="title">The label of the scope.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="id" /> or <paramref name="title" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     Each scope needs a unique identifier, ignoring case. An empty or white space identifier
    ///     or title, or a repeated identifier, is a configuration problem, and the scope is left
    ///     out.
    /// </remarks>
    public EfCoreResourceScopesBuilder<TEntity> Add(string id, string title) =>
        AddScope(id, title, null, null);

    /// <summary>
    ///     Adds and configures a scope that shows every record.
    /// </summary>
    /// <param name="id">The identifier of the scope.</param>
    /// <param name="title">The label of the scope.</param>
    /// <param name="configure">A delegate that configures the scope.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="id" />, <paramref name="title" /> or <paramref name="configure" /> is
    ///     <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     Each scope needs a unique identifier, ignoring case. An empty or white space identifier
    ///     or title, or a repeated identifier, is a configuration problem, and the scope is left
    ///     out.
    /// </remarks>
    public EfCoreResourceScopesBuilder<TEntity> Add(
        string id,
        string title,
        Action<ResourceScopeBuilder> configure
    )
    {
        ArgumentNullException.ThrowIfNull(configure);

        return AddScope(id, title, null, configure);
    }

    /// <summary>
    ///     Adds a scope that shows the records that match a predicate.
    /// </summary>
    /// <param name="id">The identifier of the scope.</param>
    /// <param name="title">The label of the scope.</param>
    /// <param name="predicate">An expression that selects the matching records.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="id" />, <paramref name="title" /> or <paramref name="predicate" /> is
    ///     <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     Each scope needs a unique identifier, ignoring case. An empty or white space identifier
    ///     or title, or a repeated identifier, is a configuration problem, and the scope is left
    ///     out.
    /// </remarks>
    public EfCoreResourceScopesBuilder<TEntity> Add(
        string id,
        string title,
        Expression<Func<TEntity, bool>> predicate
    )
    {
        ArgumentNullException.ThrowIfNull(predicate);

        return AddScope(id, title, predicate, null);
    }

    /// <summary>
    ///     Adds and configures a scope that shows the records that match a predicate.
    /// </summary>
    /// <param name="id">The identifier of the scope.</param>
    /// <param name="title">The label of the scope.</param>
    /// <param name="predicate">An expression that selects the matching records.</param>
    /// <param name="configure">A delegate that configures the scope.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="id" />, <paramref name="title" />, <paramref name="predicate" /> or
    ///     <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     Each scope needs a unique identifier, ignoring case. An empty or white space identifier
    ///     or title, or a repeated identifier, is a configuration problem, and the scope is left
    ///     out.
    /// </remarks>
    public EfCoreResourceScopesBuilder<TEntity> Add(
        string id,
        string title,
        Expression<Func<TEntity, bool>> predicate,
        Action<ResourceScopeBuilder> configure
    )
    {
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(configure);

        return AddScope(id, title, predicate, configure);
    }

    private EfCoreResourceScopesBuilder<TEntity> AddScope(
        string id,
        string title,
        Expression<Func<TEntity, bool>>? predicate,
        Action<ResourceScopeBuilder>? configure
    )
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(title);

        AddScope(
            new EfCoreResourceScopeOptions<TEntity>
            {
                Id = id,
                Title = title,
                Predicate = predicate,
            },
            configure
        );

        return this;
    }
}
