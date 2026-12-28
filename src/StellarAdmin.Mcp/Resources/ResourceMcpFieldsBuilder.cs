using System.Linq.Expressions;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.Resources;

namespace StellarAdmin.Mcp;

/// <summary>
///     Configures which fields of a non-EF Core resource are exposed through MCP.
/// </summary>
/// <typeparam name="TResource">The type of the resource.</typeparam>
public sealed class ResourceMcpFieldsBuilder<TResource>
    where TResource : class
{
    private readonly IServiceCollection _services;

    internal ResourceMcpFieldsBuilder(IServiceCollection services) => _services = services;

    /// <summary>
    ///     Adds a single property to the MCP surface.
    /// </summary>
    /// <typeparam name="TProperty">The type of the selected property.</typeparam>
    /// <param name="property">An expression that selects the property.</param>
    /// <param name="configure">An optional delegate that customizes the field's MCP metadata.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public ResourceMcpFieldsBuilder<TResource> Add<TProperty>(
        Expression<Func<TResource, TProperty>> property,
        Action<McpFieldOptions>? configure = null
    )
    {
        ArgumentNullException.ThrowIfNull(property);
        var properties =
            ResourcePropertyPath.GetProperties(property)
            ?? throw new ArgumentException(
                "The field selector must select a property path on the resource.",
                nameof(property)
            );
        var path = ResourcePropertyPath.GetName(properties);
        _services.Configure<ResourceMcpOptions<TResource>>(options =>
            options.ExplicitFields.Add(new(path, property, configure))
        );

        return this;
    }

    /// <summary>
    ///     Exposes all supported scalar properties of the resource through MCP.
    /// </summary>
    /// <returns>A builder that can exclude specific properties.</returns>
    public ResourceMcpAllFieldsBuilder<TResource> AddAll()
    {
        _services.Configure<ResourceMcpOptions<TResource>>(options =>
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
    public ResourceMcpFieldsBuilder<TResource> Configure<TProperty>(
        Expression<Func<TResource, TProperty>> property,
        Action<McpFieldOptions> configure
    )
    {
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(configure);
        var properties =
            ResourcePropertyPath.GetProperties(property)
            ?? throw new ArgumentException(
                "The field selector must select a property path on the resource.",
                nameof(property)
            );
        var path = ResourcePropertyPath.GetName(properties);
        _services.Configure<ResourceMcpOptions<TResource>>(options =>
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

/// <summary>
///     Excludes specific properties after calling <see cref="ResourceMcpFieldsBuilder{TResource}.AddAll" />.
/// </summary>
/// <typeparam name="TResource">The type of the resource.</typeparam>
public sealed class ResourceMcpAllFieldsBuilder<TResource>
    where TResource : class
{
    private readonly IServiceCollection _services;

    internal ResourceMcpAllFieldsBuilder(IServiceCollection services) => _services = services;

    /// <summary>
    ///     Excludes the selected property from the MCP surface.
    /// </summary>
    /// <typeparam name="TProperty">The type of the selected property.</typeparam>
    /// <param name="property">An expression that selects the property to exclude.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public ResourceMcpAllFieldsBuilder<TResource> Exclude<TProperty>(
        Expression<Func<TResource, TProperty>> property
    )
    {
        ArgumentNullException.ThrowIfNull(property);
        var properties =
            ResourcePropertyPath.GetProperties(property)
            ?? throw new ArgumentException(
                "The excluded field selector must select a property path on the resource.",
                nameof(property)
            );
        var path = ResourcePropertyPath.GetName(properties);
        _services.Configure<ResourceMcpOptions<TResource>>(options =>
            options.ExcludedPaths.Add(path)
        );

        return this;
    }
}
