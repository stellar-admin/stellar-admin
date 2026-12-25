using System.Linq.Expressions;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.Resources;

namespace StellarAdmin.Mcp.EntityFrameworkCore;

/// <summary>
///     Excludes specific properties after calling <see cref="EfCoreMcpFieldsBuilder{TEntity}.AddAll" />.
/// </summary>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
public sealed class EfCoreMcpAllFieldsBuilder<TEntity>
    where TEntity : class
{
    private readonly IServiceCollection _services;

    internal EfCoreMcpAllFieldsBuilder(IServiceCollection services) => _services = services;

    /// <summary>
    ///     Excludes the selected property from the MCP surface.
    /// </summary>
    /// <typeparam name="TProperty">The type of the selected property.</typeparam>
    /// <param name="property">An expression that selects the property to exclude.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    public EfCoreMcpAllFieldsBuilder<TEntity> Exclude<TProperty>(
        Expression<Func<TEntity, TProperty>> property
    )
    {
        ArgumentNullException.ThrowIfNull(property);
        var properties =
            ResourcePropertyPath.GetProperties(property)
            ?? throw new ArgumentException(
                "The excluded field selector must select a property path on the entity.",
                nameof(property)
            );
        var path = ResourcePropertyPath.GetName(properties);
        _services.Configure<EfCoreResourceMcpOptions<TEntity>>(options =>
            options.ExcludedPaths.Add(path)
        );

        return this;
    }
}
