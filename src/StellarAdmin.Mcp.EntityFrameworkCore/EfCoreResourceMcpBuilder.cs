using System.Linq.Expressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.Resources;

namespace StellarAdmin.Mcp.EntityFrameworkCore;

/// <summary>
///     Configures how an EF Core resource is exposed through MCP.
/// </summary>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
public sealed class EfCoreResourceMcpBuilder<TEntity>
    where TEntity : class
{
    private readonly IServiceCollection _services;

    internal EfCoreResourceMcpBuilder(IServiceCollection services) => _services = services;

    /// <summary>
    ///     Sets the default page size for <c>list_records</c> on this resource.
    /// </summary>
    public int DefaultPageSize
    {
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
                options.DefaultPageSize = value
            );
        }
    }

    /// <summary>
    ///     Sets a short description of the resource shown to MCP agents.
    /// </summary>
    public string? Description
    {
        set =>
            _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
                options.Description = value
            );
    }

    /// <summary>
    ///     Sets the maximum page size for <c>list_records</c> on this resource.
    /// </summary>
    public int MaxPageSize
    {
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
                options.MaxPageSize = value
            );
        }
    }

    /// <summary>
    ///     Enables MCP record creation (<c>create_record</c>) for this resource.
    /// </summary>
    /// <param name="configure">A delegate that configures writable fields, events, and authorization.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreResourceMcpBuilder<TEntity> AllowCreate(
        Action<EfCoreMcpCreateBuilder<TEntity>> configure
    )
    {
        ArgumentNullException.ThrowIfNull(configure);
        _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options => options.Create ??= new());
        configure(new(_services));

        return this;
    }

    /// <summary>
    ///     Enables MCP record deletion (<c>delete_record</c>) for this resource.
    /// </summary>
    /// <param name="configure">An optional delegate that configures delete events and authorization.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreResourceMcpBuilder<TEntity> AllowDelete(
        Action<EfCoreMcpDeleteBuilder<TEntity>>? configure = null
    )
    {
        _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options => options.Delete ??= new());
        configure?.Invoke(new(_services));

        return this;
    }

    /// <summary>
    ///     Enables MCP record updates (<c>update_record</c>) for this resource with patch semantics.
    /// </summary>
    /// <param name="configure">A delegate that configures patchable fields, events, and authorization.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreResourceMcpBuilder<TEntity> AllowEdit(
        Action<EfCoreMcpEditBuilder<TEntity>> configure
    )
    {
        ArgumentNullException.ThrowIfNull(configure);
        _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options => options.Edit ??= new());
        configure(new(_services));

        return this;
    }

    /// <summary>
    ///     Sets the default sort order used by <c>list_records</c> when the caller does not specify a sort.
    /// </summary>
    /// <typeparam name="TKey">The type of the sort key.</typeparam>
    /// <param name="selector">An expression that selects the property to sort by.</param>
    /// <param name="direction">The sort direction.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreResourceMcpBuilder<TEntity> DefaultSortBy<TKey>(
        Expression<Func<TEntity, TKey>> selector,
        ResourceSortDirection direction = ResourceSortDirection.Ascending
    )
    {
        ArgumentNullException.ThrowIfNull(selector);
        var properties =
            ResourcePropertyPath.GetProperties(selector)
            ?? throw new ArgumentException(
                "The sort selector must select a property path on the entity.",
                nameof(selector)
            );
        var path = ResourcePropertyPath.GetName(properties);
        _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
            options.DefaultSort = new(path, selector, direction)
        );

        return this;
    }

    /// <summary>
    ///     Disables scopes for MCP <c>list_records</c> calls on this resource, even if scopes are
    ///     configured at the resource level.
    /// </summary>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreResourceMcpBuilder<TEntity> DisableScopes()
    {
        _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
        {
            options.ScopesDisabled = true;
            options.HasScopesOverride = false;
            options.Scopes.Clear();
            options.DefaultScope = null;
        });

        return this;
    }

    /// <summary>
    ///     Disables free-text search for MCP <c>list_records</c> calls on this resource, even if
    ///     search is configured at the resource level.
    /// </summary>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreResourceMcpBuilder<TEntity> DisableSearch()
    {
        _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
        {
            options.SearchDisabled = true;
            options.Search = null;
        });

        return this;
    }

    /// <summary>
    ///     Configures named scopes available to MCP <c>list_records</c> calls on this resource,
    ///     replacing any resource-level scopes.
    /// </summary>
    /// <param name="configure">A delegate that defines the scopes.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreResourceMcpBuilder<TEntity> EnableScopes(
        Action<EfCoreMcpScopesBuilder<TEntity>> configure
    )
    {
        ArgumentNullException.ThrowIfNull(configure);
        _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
        {
            options.ScopesDisabled = false;
            options.HasScopesOverride = true;
            options.Scopes.Clear();
            options.DefaultScope = null;
        });
        configure(new(_services));

        return this;
    }

    /// <summary>
    ///     Enables free-text search for MCP <c>list_records</c> calls on this resource, overriding
    ///     any resource-level search configuration.
    /// </summary>
    /// <param name="predicate">A factory that builds a filter expression for the caller's search term.</param>
    /// <param name="configure">An optional delegate that configures search metadata.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreResourceMcpBuilder<TEntity> EnableSearch(
        Func<string, Expression<Func<TEntity, bool>>> predicate,
        Action<McpSearchOptions>? configure = null
    )
    {
        ArgumentNullException.ThrowIfNull(predicate);
        var searchOptions = new McpSearchOptions();
        configure?.Invoke(searchOptions);
        _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
        {
            options.SearchDisabled = false;
            options.Search = new(predicate, searchOptions.Description);
        });

        return this;
    }

    /// <summary>
    ///     Configures which fields are exposed through MCP for this resource.
    /// </summary>
    /// <param name="configure">A delegate that adds, excludes, or customizes fields.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreResourceMcpBuilder<TEntity> Fields(
        Action<EfCoreMcpFieldsBuilder<TEntity>> configure
    )
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(new(_services));

        return this;
    }

    /// <summary>
    ///     Requires the caller to satisfy the specified authorization policies to access this resource through MCP.
    /// </summary>
    /// <param name="policyNames">One or more ASP.NET Core authorization policy names.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreResourceMcpBuilder<TEntity> RequireAuthorization(params string[] policyNames)
    {
        ArgumentNullException.ThrowIfNull(policyNames);
        _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
        {
            if (policyNames.Length == 0)
            {
                options.AuthorizationMetadata.Add(new AuthorizeAttribute());
            }
            else
            {
                foreach (var policy in policyNames)
                {
                    options.AuthorizationMetadata.Add(new AuthorizeAttribute(policy));
                }
            }
        });

        return this;
    }
}
