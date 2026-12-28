using System.Linq.Expressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StellarAdmin.Resources;

namespace StellarAdmin.Mcp;

/// <summary>
///     Configures how a non-EF Core resource is exposed through MCP.
/// </summary>
/// <typeparam name="TResource">The type of the resource.</typeparam>
public sealed class ResourceMcpBuilder<TResource>
    where TResource : class
{
    private readonly IServiceCollection _services;

    internal ResourceMcpBuilder(IServiceCollection services) => _services = services;

    /// <summary>
    ///     Sets the default page size for <c>list_records</c> on this resource.
    /// </summary>
    public int DefaultPageSize
    {
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            _services.Configure<ResourceMcpOptions<TResource>>(options =>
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
            _services.Configure<ResourceMcpOptions<TResource>>(options =>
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
            _services.Configure<ResourceMcpOptions<TResource>>(options =>
                options.MaxPageSize = value
            );
        }
    }

    /// <summary>
    ///     Enables MCP record creation (<c>create_record</c>) using the resource's data source when it
    ///     implements <see cref="IResourceCreateHandler{TResource}" />.
    /// </summary>
    /// <param name="configure">A delegate that configures writable fields, approvals, and authorization.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public ResourceMcpBuilder<TResource> AllowCreate(
        Action<ResourceMcpCreateBuilder<TResource>> configure
    )
    {
        ArgumentNullException.ThrowIfNull(configure);
        _services.Configure<ResourceMcpOptions<TResource>>(options => options.Create ??= new());
        configure(new(_services));

        return this;
    }

    /// <summary>
    ///     Enables MCP record creation (<c>create_record</c>) using a dedicated create handler.
    /// </summary>
    /// <typeparam name="THandler">The create handler type.</typeparam>
    /// <param name="configure">A delegate that configures writable fields, approvals, and authorization.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public ResourceMcpBuilder<TResource> AllowCreate<THandler>(
        Action<ResourceMcpCreateBuilder<TResource>> configure
    )
        where THandler : class, IResourceCreateHandler<TResource>
    {
        ArgumentNullException.ThrowIfNull(configure);
        _services.TryAddScoped<THandler>();
        _services.Configure<ResourceMcpOptions<TResource>>(options =>
        {
            var create = options.Create ??= new();
            create.HandlerType = typeof(THandler);
        });
        configure(new(_services));

        return this;
    }

    /// <summary>
    ///     Enables MCP record deletion (<c>delete_record</c>) using the resource's data source when it
    ///     implements <see cref="IResourceDeleteHandler{TResource}" />.
    /// </summary>
    /// <param name="configure">An optional delegate that configures approvals and authorization.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public ResourceMcpBuilder<TResource> AllowDelete(
        Action<ResourceMcpDeleteBuilder<TResource>>? configure = null
    )
    {
        _services.Configure<ResourceMcpOptions<TResource>>(options => options.Delete ??= new());
        configure?.Invoke(new(_services));

        return this;
    }

    /// <summary>
    ///     Enables MCP record deletion (<c>delete_record</c>) using a dedicated delete handler.
    /// </summary>
    /// <typeparam name="THandler">The delete handler type.</typeparam>
    /// <param name="configure">An optional delegate that configures approvals and authorization.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public ResourceMcpBuilder<TResource> AllowDelete<THandler>(
        Action<ResourceMcpDeleteBuilder<TResource>>? configure = null
    )
        where THandler : class, IResourceDeleteHandler<TResource>
    {
        _services.TryAddScoped<THandler>();
        _services.Configure<ResourceMcpOptions<TResource>>(options =>
        {
            var delete = options.Delete ??= new();
            delete.HandlerType = typeof(THandler);
        });
        configure?.Invoke(new(_services));

        return this;
    }

    /// <summary>
    ///     Enables MCP record updates (<c>update_record</c>) using the resource's data source when it
    ///     implements <see cref="IResourceEditHandler{TResource}" />.
    /// </summary>
    /// <param name="configure">A delegate that configures patchable fields, approvals, and authorization.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public ResourceMcpBuilder<TResource> AllowEdit(
        Action<ResourceMcpEditBuilder<TResource>> configure
    )
    {
        ArgumentNullException.ThrowIfNull(configure);
        _services.Configure<ResourceMcpOptions<TResource>>(options => options.Edit ??= new());
        configure(new(_services));

        return this;
    }

    /// <summary>
    ///     Enables MCP record updates (<c>update_record</c>) using a dedicated edit handler.
    /// </summary>
    /// <typeparam name="THandler">The edit handler type.</typeparam>
    /// <param name="configure">A delegate that configures patchable fields, approvals, and authorization.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public ResourceMcpBuilder<TResource> AllowEdit<THandler>(
        Action<ResourceMcpEditBuilder<TResource>> configure
    )
        where THandler : class, IResourceEditHandler<TResource>
    {
        ArgumentNullException.ThrowIfNull(configure);
        _services.TryAddScoped<THandler>();
        _services.Configure<ResourceMcpOptions<TResource>>(options =>
        {
            var edit = options.Edit ??= new();
            edit.HandlerType = typeof(THandler);
        });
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
    public ResourceMcpBuilder<TResource> DefaultSortBy<TKey>(
        Expression<Func<TResource, TKey>> selector,
        ResourceSortDirection direction = ResourceSortDirection.Ascending
    )
    {
        ArgumentNullException.ThrowIfNull(selector);
        var properties =
            ResourcePropertyPath.GetProperties(selector)
            ?? throw new ArgumentException(
                "The sort selector must select a property path on the resource.",
                nameof(selector)
            );
        var path = ResourcePropertyPath.GetName(properties);
        _services.Configure<ResourceMcpOptions<TResource>>(options =>
            options.DefaultSort = new(path, selector, direction)
        );

        return this;
    }

    /// <summary>
    ///     Disables scopes for MCP <c>list_records</c> calls on this resource, even if scopes are
    ///     configured at the resource level.
    /// </summary>
    /// <returns>The builder, so that calls can be chained.</returns>
    public ResourceMcpBuilder<TResource> DisableScopes()
    {
        _services.Configure<ResourceMcpOptions<TResource>>(options =>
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
    public ResourceMcpBuilder<TResource> DisableSearch()
    {
        _services.Configure<ResourceMcpOptions<TResource>>(options =>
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
    public ResourceMcpBuilder<TResource> EnableScopes(Action<ResourceMcpScopesBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        _services.Configure<ResourceMcpOptions<TResource>>(options =>
        {
            options.ScopesDisabled = false;
            options.HasScopesOverride = true;
            options.Scopes.Clear();
            options.DefaultScope = null;
        });
        configure(
            new(
                scope =>
                    _services.Configure<ResourceMcpOptions<TResource>>(options =>
                        options.Scopes.Add(scope)
                    ),
                defaultScope =>
                    _services.Configure<ResourceMcpOptions<TResource>>(options =>
                        options.DefaultScope = defaultScope
                    )
            )
        );

        return this;
    }

    /// <summary>
    ///     Enables free-text search for MCP <c>list_records</c> calls on this resource, overriding
    ///     any resource-level search configuration.
    /// </summary>
    /// <param name="configure">An optional delegate that configures search metadata.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public ResourceMcpBuilder<TResource> EnableSearch(Action<McpSearchOptions>? configure = null)
    {
        var searchOptions = new McpSearchOptions();
        configure?.Invoke(searchOptions);
        _services.Configure<ResourceMcpOptions<TResource>>(options =>
        {
            options.SearchDisabled = false;
            options.Search = new(searchOptions.Description);
        });

        return this;
    }

    /// <summary>
    ///     Configures which fields are exposed through MCP for this resource.
    /// </summary>
    /// <param name="configure">A delegate that adds, excludes, or customizes fields.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public ResourceMcpBuilder<TResource> Fields(
        Action<ResourceMcpFieldsBuilder<TResource>> configure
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
    public ResourceMcpBuilder<TResource> RequireAuthorization(params string[] policyNames)
    {
        ArgumentNullException.ThrowIfNull(policyNames);
        _services.Configure<ResourceMcpOptions<TResource>>(options =>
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

    /// <summary>
    ///     Configures a dedicated view handler used by <c>get_record</c> and mutation baseline lookups.
    /// </summary>
    /// <typeparam name="THandler">The view handler type.</typeparam>
    /// <returns>The builder, so that calls can be chained.</returns>
    public ResourceMcpBuilder<TResource> UseViewHandler<THandler>()
        where THandler : class, IResourceViewHandler<TResource>
    {
        _services.TryAddScoped<THandler>();
        _services.Configure<ResourceMcpOptions<TResource>>(options =>
            options.ViewHandlerType = typeof(THandler)
        );

        return this;
    }
}
