using System.Linq.Expressions;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.Resources;

namespace StellarAdmin.Mcp.EntityFrameworkCore;

/// <summary>
///     Configures the writable fields exposed for an MCP create or update operation on an EF Core resource.
/// </summary>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
public sealed class EfCoreMcpWriteFieldsBuilder<TEntity>
    where TEntity : class
{
    private readonly Action<Action<EfCoreMcpWriteFieldSet>> _configure;

    internal EfCoreMcpWriteFieldsBuilder(Action<Action<EfCoreMcpWriteFieldSet>> configure) =>
        _configure = configure;

    /// <summary>
    ///     Adds a writable field to the MCP operation allowlist.
    /// </summary>
    /// <typeparam name="TProperty">The type of the property.</typeparam>
    /// <param name="selector">An expression that selects a property on the entity.</param>
    /// <param name="configure">An optional delegate that customizes the field's MCP metadata.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreMcpWriteFieldsBuilder<TEntity> Add<TProperty>(
        Expression<Func<TEntity, TProperty>> selector,
        Action<McpWriteFieldOptions>? configure = null
    )
    {
        ArgumentNullException.ThrowIfNull(selector);
        var path = GetRequiredPath(selector, nameof(selector));
        _configure(set => set.ExplicitFields.Add(new(path, selector, configure)));

        return this;
    }

    /// <summary>
    ///     Exposes all non-key, non-generated scalar and owned properties of the entity for this write operation.
    /// </summary>
    /// <returns>A builder that can exclude specific properties.</returns>
    public EfCoreMcpAllWriteFieldsBuilder<TEntity> AddAll()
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
    public EfCoreMcpWriteFieldsBuilder<TEntity> Configure<TProperty>(
        Expression<Func<TEntity, TProperty>> selector,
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
                "The selector must select a property path on the entity.",
                paramName
            );

        return ResourcePropertyPath.GetName(properties);
    }
}

/// <summary>
///     Excludes specific properties after calling <see cref="EfCoreMcpWriteFieldsBuilder{TEntity}.AddAll" />.
/// </summary>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
public sealed class EfCoreMcpAllWriteFieldsBuilder<TEntity>
    where TEntity : class
{
    private readonly Action<Action<EfCoreMcpWriteFieldSet>> _configure;

    internal EfCoreMcpAllWriteFieldsBuilder(Action<Action<EfCoreMcpWriteFieldSet>> configure) =>
        _configure = configure;

    /// <summary>
    ///     Excludes a property from the writable fields added by <c>AddAll()</c>.
    /// </summary>
    /// <typeparam name="TProperty">The type of the property.</typeparam>
    /// <param name="selector">An expression that selects the property to exclude.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreMcpAllWriteFieldsBuilder<TEntity> Exclude<TProperty>(
        Expression<Func<TEntity, TProperty>> selector
    )
    {
        ArgumentNullException.ThrowIfNull(selector);
        var properties =
            ResourcePropertyPath.GetProperties(selector)
            ?? throw new ArgumentException(
                "The selector must select a property path on the entity.",
                nameof(selector)
            );
        var path = ResourcePropertyPath.GetName(properties);
        _configure(set => set.ExcludedPaths.Add(path));

        return this;
    }
}
