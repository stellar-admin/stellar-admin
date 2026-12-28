using System.Linq.Expressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.Resources;

namespace StellarAdmin.Mcp;

/// <summary>
///     Configures MCP record creation (<c>create_record</c>) for a non-EF Core resource.
/// </summary>
/// <typeparam name="TResource">The type of the resource.</typeparam>
public sealed class ResourceMcpCreateBuilder<TResource>
    where TResource : class
{
    private readonly IServiceCollection _services;

    internal ResourceMcpCreateBuilder(IServiceCollection services) => _services = services;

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

            _services.Configure<ResourceMcpOptions<TResource>>(options =>
                (options.Create ??= new()).ApprovalExpiration = value
            );
        }
    }

    /// <summary>
    ///     Sets a delegate that formats the human-readable summary shown in the approvals inbox for staged creates.
    /// </summary>
    public Func<McpCreateApprovalContext<TResource>, string>? ApprovalSummary
    {
        set =>
            _services.Configure<ResourceMcpOptions<TResource>>(options =>
                (options.Create ??= new()).ApprovalSummary = value
            );
    }

    /// <summary>
    ///     Sets whether every MCP create on this resource is staged for human approval instead of applying immediately.
    /// </summary>
    public bool RequireApproval
    {
        set =>
            _services.Configure<ResourceMcpOptions<TResource>>(options =>
                (options.Create ??= new()).RequireApproval = value
            );
    }

    /// <summary>
    ///     Sets whether the MCP agent must supply a non-empty <c>reason</c> when calling <c>create_record</c>.
    /// </summary>
    public bool RequireReason
    {
        set =>
            _services.Configure<ResourceMcpOptions<TResource>>(options =>
                (options.Create ??= new()).RequireReason = value
            );
    }

    /// <summary>
    ///     Configures which fields an MCP agent may supply when creating a record.
    /// </summary>
    /// <param name="configure">A delegate that adds, excludes, or customizes writable fields.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public ResourceMcpCreateBuilder<TResource> Fields(
        Action<ResourceMcpWriteFieldsBuilder<TResource>> configure
    )
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(
            new(apply =>
                _services.Configure<ResourceMcpOptions<TResource>>(options =>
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
    public ResourceMcpCreateBuilder<TResource> RequireApprovalWhen(
        Func<McpCreateApprovalContext<TResource>, bool> predicate
    )
    {
        ArgumentNullException.ThrowIfNull(predicate);
        _services.Configure<ResourceMcpOptions<TResource>>(options =>
            (options.Create ??= new()).ApprovalPredicate = predicate
        );

        return this;
    }

    /// <summary>
    ///     Requires the caller to satisfy the specified authorization policies to create records through MCP.
    /// </summary>
    /// <param name="policyNames">One or more ASP.NET Core authorization policy names.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public ResourceMcpCreateBuilder<TResource> RequireAuthorization(params string[] policyNames)
    {
        ArgumentNullException.ThrowIfNull(policyNames);
        _services.Configure<ResourceMcpOptions<TResource>>(options =>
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
///     Configures MCP record updates (<c>update_record</c>) for a non-EF Core resource.
/// </summary>
/// <typeparam name="TResource">The type of the resource.</typeparam>
public sealed class ResourceMcpEditBuilder<TResource>
    where TResource : class
{
    private readonly IServiceCollection _services;

    internal ResourceMcpEditBuilder(IServiceCollection services) => _services = services;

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

            _services.Configure<ResourceMcpOptions<TResource>>(options =>
                (options.Edit ??= new()).ApprovalExpiration = value
            );
        }
    }

    /// <summary>
    ///     Sets a delegate that formats the human-readable summary shown in the approvals inbox for staged edits.
    /// </summary>
    public Func<McpEditApprovalContext<TResource>, string>? ApprovalSummary
    {
        set =>
            _services.Configure<ResourceMcpOptions<TResource>>(options =>
                (options.Edit ??= new()).ApprovalSummary = value
            );
    }

    /// <summary>
    ///     Sets whether every MCP edit on this resource is staged for human approval instead of applying immediately.
    /// </summary>
    public bool RequireApproval
    {
        set =>
            _services.Configure<ResourceMcpOptions<TResource>>(options =>
                (options.Edit ??= new()).RequireApproval = value
            );
    }

    /// <summary>
    ///     Sets whether the MCP agent must supply a non-empty <c>reason</c> when calling <c>update_record</c>.
    /// </summary>
    public bool RequireReason
    {
        set =>
            _services.Configure<ResourceMcpOptions<TResource>>(options =>
                (options.Edit ??= new()).RequireReason = value
            );
    }

    /// <summary>
    ///     Configures which fields an MCP agent may patch when updating a record.
    /// </summary>
    /// <param name="configure">A delegate that adds, excludes, or customizes writable fields.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public ResourceMcpEditBuilder<TResource> Fields(
        Action<ResourceMcpWriteFieldsBuilder<TResource>> configure
    )
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(
            new(apply =>
                _services.Configure<ResourceMcpOptions<TResource>>(options =>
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
    public ResourceMcpEditBuilder<TResource> RequireApprovalWhen(
        Func<McpEditApprovalContext<TResource>, bool> predicate
    )
    {
        ArgumentNullException.ThrowIfNull(predicate);
        _services.Configure<ResourceMcpOptions<TResource>>(options =>
            (options.Edit ??= new()).ApprovalPredicate = predicate
        );

        return this;
    }

    /// <summary>
    ///     Requires the caller to satisfy the specified authorization policies to update records through MCP.
    /// </summary>
    /// <param name="policyNames">One or more ASP.NET Core authorization policy names.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public ResourceMcpEditBuilder<TResource> RequireAuthorization(params string[] policyNames)
    {
        ArgumentNullException.ThrowIfNull(policyNames);
        _services.Configure<ResourceMcpOptions<TResource>>(options =>
        {
            var edit = options.Edit ??= new();
            ResourceMcpCreateBuilder<TResource>.AddAuthorizationMetadata(
                edit.AuthorizationMetadata,
                policyNames
            );
        });

        return this;
    }
}

/// <summary>
///     Configures MCP record deletion (<c>delete_record</c>) for a non-EF Core resource.
/// </summary>
/// <typeparam name="TResource">The type of the resource.</typeparam>
public sealed class ResourceMcpDeleteBuilder<TResource>
    where TResource : class
{
    private readonly IServiceCollection _services;

    internal ResourceMcpDeleteBuilder(IServiceCollection services) => _services = services;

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

            _services.Configure<ResourceMcpOptions<TResource>>(options =>
                (options.Delete ??= new()).ApprovalExpiration = value
            );
        }
    }

    /// <summary>
    ///     Sets a delegate that formats the human-readable summary shown in the approvals inbox for staged deletes.
    /// </summary>
    public Func<McpDeleteApprovalContext<TResource>, string>? ApprovalSummary
    {
        set =>
            _services.Configure<ResourceMcpOptions<TResource>>(options =>
                (options.Delete ??= new()).ApprovalSummary = value
            );
    }

    /// <summary>
    ///     Sets whether every MCP delete on this resource is staged for human approval instead of applying immediately.
    /// </summary>
    public bool RequireApproval
    {
        set =>
            _services.Configure<ResourceMcpOptions<TResource>>(options =>
                (options.Delete ??= new()).RequireApproval = value
            );
    }

    /// <summary>
    ///     Sets whether the MCP agent must supply a non-empty <c>reason</c> when calling <c>delete_record</c>.
    /// </summary>
    public bool RequireReason
    {
        set =>
            _services.Configure<ResourceMcpOptions<TResource>>(options =>
                (options.Delete ??= new()).RequireReason = value
            );
    }

    /// <summary>
    ///     Configures a predicate that determines per request whether an MCP delete must be staged for human approval.
    /// </summary>
    /// <param name="predicate">A delegate returning <see langword="true" /> when approval is required.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public ResourceMcpDeleteBuilder<TResource> RequireApprovalWhen(
        Func<McpDeleteApprovalContext<TResource>, bool> predicate
    )
    {
        ArgumentNullException.ThrowIfNull(predicate);
        _services.Configure<ResourceMcpOptions<TResource>>(options =>
            (options.Delete ??= new()).ApprovalPredicate = predicate
        );

        return this;
    }

    /// <summary>
    ///     Requires the caller to satisfy the specified authorization policies to delete records through MCP.
    /// </summary>
    /// <param name="policyNames">One or more ASP.NET Core authorization policy names.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public ResourceMcpDeleteBuilder<TResource> RequireAuthorization(params string[] policyNames)
    {
        ArgumentNullException.ThrowIfNull(policyNames);
        _services.Configure<ResourceMcpOptions<TResource>>(options =>
        {
            var delete = options.Delete ??= new();
            ResourceMcpCreateBuilder<TResource>.AddAuthorizationMetadata(
                delete.AuthorizationMetadata,
                policyNames
            );
        });

        return this;
    }
}

/// <summary>
///     Configures the writable fields exposed for an MCP create or update operation on a non-EF Core resource.
/// </summary>
/// <typeparam name="TResource">The type of the resource.</typeparam>
public sealed class ResourceMcpWriteFieldsBuilder<TResource>
    where TResource : class
{
    private readonly Action<Action<ResourceMcpWriteFieldSet>> _configure;

    internal ResourceMcpWriteFieldsBuilder(Action<Action<ResourceMcpWriteFieldSet>> configure) =>
        _configure = configure;

    /// <summary>
    ///     Adds a writable field to the MCP operation allowlist.
    /// </summary>
    /// <typeparam name="TProperty">The type of the property.</typeparam>
    /// <param name="selector">An expression that selects a property on the resource.</param>
    /// <param name="configure">An optional delegate that customizes the field's MCP metadata.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public ResourceMcpWriteFieldsBuilder<TResource> Add<TProperty>(
        Expression<Func<TResource, TProperty>> selector,
        Action<McpWriteFieldOptions>? configure = null
    )
    {
        ArgumentNullException.ThrowIfNull(selector);
        var path = GetRequiredPath(selector, nameof(selector));
        _configure(set => set.ExplicitFields.Add(new(path, selector, configure)));

        return this;
    }

    /// <summary>
    ///     Exposes all non-key supported scalar properties of the resource for this write operation.
    /// </summary>
    /// <returns>A builder that can exclude specific properties.</returns>
    public ResourceMcpAllWriteFieldsBuilder<TResource> AddAll()
    {
        _configure(set => set.IncludeAllScalarFields = true);

        return new(_configure);
    }

    /// <summary>
    ///     Customizes a writable field that was added via <see cref="AddAll" /> or <see cref="Add{TProperty}" />.
    /// </summary>
    /// <typeparam name="TProperty">The type of the property.</typeparam>
    /// <param name="selector">An expression that selects the property to customize.</param>
    /// <param name="configure">A delegate that customizes the field's MCP metadata.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public ResourceMcpWriteFieldsBuilder<TResource> Configure<TProperty>(
        Expression<Func<TResource, TProperty>> selector,
        Action<McpWriteFieldOptions> configure
    )
    {
        ArgumentNullException.ThrowIfNull(selector);
        ArgumentNullException.ThrowIfNull(configure);
        var path = GetRequiredPath(selector, nameof(selector));
        _configure(set =>
        {
            if (!set.FieldConfigurations.TryGetValue(path, out var list))
            {
                list = [];
                set.FieldConfigurations[path] = list;
            }

            list.Add(configure);
        });

        return this;
    }

    private static string GetRequiredPath(LambdaExpression selector, string paramName)
    {
        var properties =
            ResourcePropertyPath.GetProperties(selector)
            ?? throw new ArgumentException(
                "The selector must select a property path on the resource.",
                paramName
            );

        return ResourcePropertyPath.GetName(properties);
    }
}

/// <summary>
///     Excludes specific properties after calling <see cref="ResourceMcpWriteFieldsBuilder{TResource}.AddAll" />.
/// </summary>
/// <typeparam name="TResource">The type of the resource.</typeparam>
public sealed class ResourceMcpAllWriteFieldsBuilder<TResource>
    where TResource : class
{
    private readonly Action<Action<ResourceMcpWriteFieldSet>> _configure;

    internal ResourceMcpAllWriteFieldsBuilder(Action<Action<ResourceMcpWriteFieldSet>> configure) =>
        _configure = configure;

    /// <summary>
    ///     Excludes a property from the writable fields added by <c>AddAll()</c>.
    /// </summary>
    /// <typeparam name="TProperty">The type of the property.</typeparam>
    /// <param name="selector">An expression that selects the property to exclude.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public ResourceMcpAllWriteFieldsBuilder<TResource> Exclude<TProperty>(
        Expression<Func<TResource, TProperty>> selector
    )
    {
        ArgumentNullException.ThrowIfNull(selector);
        var properties =
            ResourcePropertyPath.GetProperties(selector)
            ?? throw new ArgumentException(
                "The selector must select a property path on the resource.",
                nameof(selector)
            );
        var path = ResourcePropertyPath.GetName(properties);
        _configure(set => set.ExcludedPaths.Add(path));

        return this;
    }
}
