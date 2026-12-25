using System.Linq.Expressions;
using Microsoft.Extensions.DependencyInjection;

namespace StellarAdmin.Mcp.EntityFrameworkCore;

/// <summary>
///     Configures named scopes for MCP <c>list_records</c> calls on an EF Core resource.
/// </summary>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
public sealed class EfCoreMcpScopesBuilder<TEntity>
    where TEntity : class
{
    private readonly IServiceCollection _services;

    internal EfCoreMcpScopesBuilder(IServiceCollection services) => _services = services;

    /// <summary>
    ///     Sets the scope key applied when a caller omits <c>scope</c>.
    /// </summary>
    public string? DefaultScope
    {
        set =>
            _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
                options.DefaultScope = value
            );
    }

    /// <summary>
    ///     Adds a named scope with an optional filter predicate.
    /// </summary>
    /// <param name="key">The scope key passed by MCP callers.</param>
    /// <param name="label">The human-readable label for the scope.</param>
    /// <param name="filter">An optional filter expression applied when the scope is selected.</param>
    /// <param name="configure">An optional delegate that configures scope metadata.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreMcpScopesBuilder<TEntity> Add(
        string key,
        string label,
        Expression<Func<TEntity, bool>>? filter = null,
        Action<McpScopeOptions>? configure = null
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        var scopeOptions = new McpScopeOptions();
        configure?.Invoke(scopeOptions);
        _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
            options.Scopes.Add(new(key, label, filter, scopeOptions.Description))
        );

        return this;
    }
}
