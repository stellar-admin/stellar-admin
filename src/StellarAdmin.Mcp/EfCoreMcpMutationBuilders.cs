using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.EntityFrameworkCore;

namespace StellarAdmin.Mcp;

/// <summary>
///     Configures MCP record creation (<c>create_record</c>) for an EF Core resource.
/// </summary>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
public sealed class EfCoreMcpCreateBuilder<TEntity>
    where TEntity : class
{
    private readonly IServiceCollection _services;

    internal EfCoreMcpCreateBuilder(IServiceCollection services) => _services = services;

    /// <summary>
    ///     Configures create lifecycle events (<c>OnInitialized</c>, <c>OnCreating</c>, <c>OnCreated</c>) for MCP creates.
    /// </summary>
    /// <param name="configure">A delegate that configures the create events.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreMcpCreateBuilder<TEntity> Events(
        Action<EfCoreCreateEvents<TEntity, TEntity>> configure
    )
    {
        ArgumentNullException.ThrowIfNull(configure);
        _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
        {
            var create = options.Create ??= new();
            create.Events ??= new();
            configure(create.Events);
        });

        return this;
    }

    /// <summary>
    ///     Configures which fields an MCP agent may supply when creating a record.
    /// </summary>
    /// <param name="configure">A delegate that adds, excludes, or customizes writable fields.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreMcpCreateBuilder<TEntity> Fields(
        Action<EfCoreMcpWriteFieldsBuilder<TEntity>> configure
    )
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(
            new(apply =>
                _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
                {
                    var create = options.Create ??= new();
                    apply(create.Fields);
                })
            )
        );

        return this;
    }

    /// <summary>
    ///     Requires the caller to satisfy the specified authorization policies to create records through MCP.
    /// </summary>
    /// <param name="policyNames">One or more ASP.NET Core authorization policy names.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreMcpCreateBuilder<TEntity> RequireAuthorization(params string[] policyNames)
    {
        ArgumentNullException.ThrowIfNull(policyNames);
        _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
        {
            var create = options.Create ??= new();
            AddAuthorizationMetadata(create.AuthorizationMetadata, policyNames);
        });

        return this;
    }

    internal static void AddAuthorizationMetadata(List<object> target, string[] policyNames)
    {
        if (policyNames.Length == 0)
        {
            target.Add(new AuthorizeAttribute());
        }
        else
        {
            foreach (var policy in policyNames)
            {
                target.Add(new AuthorizeAttribute(policy));
            }
        }
    }
}

/// <summary>
///     Configures MCP record updates (<c>update_record</c>) for an EF Core resource.
/// </summary>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
public sealed class EfCoreMcpEditBuilder<TEntity>
    where TEntity : class
{
    private readonly IServiceCollection _services;

    internal EfCoreMcpEditBuilder(IServiceCollection services) => _services = services;

    /// <summary>
    ///     Configures edit lifecycle events (<c>OnLoaded</c>, <c>OnUpdating</c>, <c>OnUpdated</c>) for MCP updates.
    /// </summary>
    /// <param name="configure">A delegate that configures the edit events.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreMcpEditBuilder<TEntity> Events(
        Action<EfCoreEditEvents<TEntity, TEntity>> configure
    )
    {
        ArgumentNullException.ThrowIfNull(configure);
        _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
        {
            var edit = options.Edit ??= new();
            edit.Events ??= new();
            configure(edit.Events);
        });

        return this;
    }

    /// <summary>
    ///     Configures which fields an MCP agent may patch when updating a record.
    /// </summary>
    /// <param name="configure">A delegate that adds, excludes, or customizes writable fields.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreMcpEditBuilder<TEntity> Fields(
        Action<EfCoreMcpWriteFieldsBuilder<TEntity>> configure
    )
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(
            new(apply =>
                _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
                {
                    var edit = options.Edit ??= new();
                    apply(edit.Fields);
                })
            )
        );

        return this;
    }

    /// <summary>
    ///     Requires the caller to satisfy the specified authorization policies to update records through MCP.
    /// </summary>
    /// <param name="policyNames">One or more ASP.NET Core authorization policy names.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreMcpEditBuilder<TEntity> RequireAuthorization(params string[] policyNames)
    {
        ArgumentNullException.ThrowIfNull(policyNames);
        _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
        {
            var edit = options.Edit ??= new();
            EfCoreMcpCreateBuilder<TEntity>.AddAuthorizationMetadata(
                edit.AuthorizationMetadata,
                policyNames
            );
        });

        return this;
    }
}

/// <summary>
///     Configures MCP record deletion (<c>delete_record</c>) for an EF Core resource.
/// </summary>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
public sealed class EfCoreMcpDeleteBuilder<TEntity>
    where TEntity : class
{
    private readonly IServiceCollection _services;

    internal EfCoreMcpDeleteBuilder(IServiceCollection services) => _services = services;

    /// <summary>
    ///     Configures delete lifecycle events (<c>OnDeleting</c>, <c>OnDeleted</c>) for MCP deletes.
    /// </summary>
    /// <param name="configure">A delegate that configures the delete events.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreMcpDeleteBuilder<TEntity> Events(Action<EfCoreDeleteEvents<TEntity>> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
        {
            var delete = options.Delete ??= new();
            delete.Events ??= new();
            configure(delete.Events);
        });

        return this;
    }

    /// <summary>
    ///     Requires the caller to satisfy the specified authorization policies to delete records through MCP.
    /// </summary>
    /// <param name="policyNames">One or more ASP.NET Core authorization policy names.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreMcpDeleteBuilder<TEntity> RequireAuthorization(params string[] policyNames)
    {
        ArgumentNullException.ThrowIfNull(policyNames);
        _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
        {
            var delete = options.Delete ??= new();
            EfCoreMcpCreateBuilder<TEntity>.AddAuthorizationMetadata(
                delete.AuthorizationMetadata,
                policyNames
            );
        });

        return this;
    }
}
