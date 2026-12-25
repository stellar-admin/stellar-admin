using System.Linq.Expressions;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.Resources;

namespace StellarAdmin.Mcp.EntityFrameworkCore;

/// <summary>
///     Configures which fields of an EF Core resource are exposed through MCP.
/// </summary>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
public sealed class EfCoreMcpFieldsBuilder<TEntity>
    where TEntity : class
{
    private readonly IServiceCollection _services;

    internal EfCoreMcpFieldsBuilder(IServiceCollection services) => _services = services;

    /// <summary>
    ///     Adds a single scalar, owned, or reference property to the MCP surface.
    /// </summary>
    /// <typeparam name="TProperty">The type of the selected property.</typeparam>
    /// <param name="property">An expression that selects the property.</param>
    /// <param name="configure">An optional delegate that customizes the field's MCP metadata.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreMcpFieldsBuilder<TEntity> Add<TProperty>(
        Expression<Func<TEntity, TProperty>> property,
        Action<McpFieldOptions>? configure = null
    )
    {
        ArgumentNullException.ThrowIfNull(property);
        var properties =
            ResourcePropertyPath.GetProperties(property)
            ?? throw new ArgumentException(
                "The field selector must select a property path on the entity.",
                nameof(property)
            );
        var path = ResourcePropertyPath.GetName(properties);
        _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
            options.ExplicitFields.Add(new(path, property, configure))
        );

        return this;
    }

    /// <summary>
    ///     Exposes all mapped scalar and owned properties of the entity through MCP.
    /// </summary>
    /// <returns>A builder that can exclude specific properties.</returns>
    public EfCoreMcpAllFieldsBuilder<TEntity> AddAll()
    {
        _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
            options.IncludeAllScalarFields = true
        );

        return new(_services);
    }

    /// <summary>
    ///     Customizes the MCP metadata of an already-exposed field.
    /// </summary>
    /// <typeparam name="TProperty">The type of the selected property.</typeparam>
    /// <param name="property">An expression that selects the property.</param>
    /// <param name="configure">A delegate that customizes the field's MCP metadata.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreMcpFieldsBuilder<TEntity> Configure<TProperty>(
        Expression<Func<TEntity, TProperty>> property,
        Action<McpFieldOptions> configure
    )
    {
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(configure);
        var properties =
            ResourcePropertyPath.GetProperties(property)
            ?? throw new ArgumentException(
                "The field selector must select a property path on the entity.",
                nameof(property)
            );
        var path = ResourcePropertyPath.GetName(properties);
        _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
        {
            if (!options.FieldConfigurations.TryGetValue(path, out var actions))
            {
                actions = [];
                options.FieldConfigurations[path] = actions;
            }

            actions.Add(configure);
        });

        return this;
    }
}
