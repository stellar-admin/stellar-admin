using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.EntityFrameworkCore;

namespace StellarAdmin.Mcp.EntityFrameworkCore;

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
    ///     Sets how long a staged create request remains valid before expiring.
    /// </summary>
    public TimeSpan? ApprovalExpiration
    {
        set
        {
            if (value is { } duration)
            {
                ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(duration, TimeSpan.Zero);
            }

            _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
                (options.Create ??= new()).ApprovalExpiration = value
            );
        }
    }

    /// <summary>
    ///     Sets a delegate that formats the human-readable summary shown in the approvals inbox for staged creates.
    /// </summary>
    public Func<McpCreateApprovalContext<TEntity>, string>? ApprovalSummary
    {
        set =>
            _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
                (options.Create ??= new()).ApprovalSummary = value
            );
    }

    /// <summary>
    ///     Sets whether every MCP create on this resource is staged for human approval instead of applying immediately.
    /// </summary>
    public bool RequireApproval
    {
        set =>
            _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
                (options.Create ??= new()).RequireApproval = value
            );
    }

    /// <summary>
    ///     Sets whether the MCP agent must supply a non-empty <c>reason</c> when calling <c>create_record</c>.
    /// </summary>
    public bool RequireReason
    {
        set =>
            _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
                (options.Create ??= new()).RequireReason = value
            );
    }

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
    ///     Configures a predicate that determines per request whether an MCP create must be staged for human approval.
    /// </summary>
    /// <param name="predicate">A delegate returning <see langword="true" /> when approval is required.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreMcpCreateBuilder<TEntity> RequireApprovalWhen(
        Func<McpCreateApprovalContext<TEntity>, bool> predicate
    )
    {
        ArgumentNullException.ThrowIfNull(predicate);
        _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
            (options.Create ??= new()).ApprovalPredicate = predicate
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
    ///     Sets how long a staged edit request remains valid before expiring.
    /// </summary>
    public TimeSpan? ApprovalExpiration
    {
        set
        {
            if (value is { } duration)
            {
                ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(duration, TimeSpan.Zero);
            }

            _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
                (options.Edit ??= new()).ApprovalExpiration = value
            );
        }
    }

    /// <summary>
    ///     Sets a delegate that formats the human-readable summary shown in the approvals inbox for staged edits.
    /// </summary>
    public Func<McpEditApprovalContext<TEntity>, string>? ApprovalSummary
    {
        set =>
            _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
                (options.Edit ??= new()).ApprovalSummary = value
            );
    }

    /// <summary>
    ///     Sets whether every MCP edit on this resource is staged for human approval instead of applying immediately.
    /// </summary>
    public bool RequireApproval
    {
        set =>
            _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
                (options.Edit ??= new()).RequireApproval = value
            );
    }

    /// <summary>
    ///     Sets whether the MCP agent must supply a non-empty <c>reason</c> when calling <c>update_record</c>.
    /// </summary>
    public bool RequireReason
    {
        set =>
            _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
                (options.Edit ??= new()).RequireReason = value
            );
    }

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
    ///     Configures a predicate that determines per request whether an MCP update must be staged for human approval.
    /// </summary>
    /// <param name="predicate">A delegate returning <see langword="true" /> when approval is required.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreMcpEditBuilder<TEntity> RequireApprovalWhen(
        Func<McpEditApprovalContext<TEntity>, bool> predicate
    )
    {
        ArgumentNullException.ThrowIfNull(predicate);
        _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
            (options.Edit ??= new()).ApprovalPredicate = predicate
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
    ///     Sets how long a staged delete request remains valid before expiring.
    /// </summary>
    public TimeSpan? ApprovalExpiration
    {
        set
        {
            if (value is { } duration)
            {
                ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(duration, TimeSpan.Zero);
            }

            _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
                (options.Delete ??= new()).ApprovalExpiration = value
            );
        }
    }

    /// <summary>
    ///     Sets a delegate that formats the human-readable summary shown in the approvals inbox for staged deletes.
    /// </summary>
    public Func<McpDeleteApprovalContext<TEntity>, string>? ApprovalSummary
    {
        set =>
            _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
                (options.Delete ??= new()).ApprovalSummary = value
            );
    }

    /// <summary>
    ///     Sets whether every MCP delete on this resource is staged for human approval instead of applying immediately.
    /// </summary>
    public bool RequireApproval
    {
        set =>
            _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
                (options.Delete ??= new()).RequireApproval = value
            );
    }

    /// <summary>
    ///     Sets whether the MCP agent must supply a non-empty <c>reason</c> when calling <c>delete_record</c>.
    /// </summary>
    public bool RequireReason
    {
        set =>
            _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
                (options.Delete ??= new()).RequireReason = value
            );
    }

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
    ///     Configures a predicate that determines per request whether an MCP delete must be staged for human approval.
    /// </summary>
    /// <param name="predicate">A delegate returning <see langword="true" /> when approval is required.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreMcpDeleteBuilder<TEntity> RequireApprovalWhen(
        Func<McpDeleteApprovalContext<TEntity>, bool> predicate
    )
    {
        ArgumentNullException.ThrowIfNull(predicate);
        _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
            (options.Delete ??= new()).ApprovalPredicate = predicate
        );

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
