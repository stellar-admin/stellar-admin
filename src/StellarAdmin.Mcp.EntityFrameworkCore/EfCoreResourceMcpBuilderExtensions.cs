using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StellarAdmin.EntityFrameworkCore;

namespace StellarAdmin.Mcp.EntityFrameworkCore;

/// <summary>
///     Extension methods for enabling MCP on EF Core resources.
/// </summary>
public static class EfCoreResourceMcpBuilderExtensions
{
    extension<TEntity>(EfCoreResourceBuilder<TEntity> resource)
        where TEntity : class
    {
        /// <summary>
        ///     Exposes this EF Core resource through the StellarAdmin MCP server (read-only by default).
        /// </summary>
        /// <param name="configure">An optional delegate that configures MCP fields, scopes, search, and authorization.</param>
        /// <returns>The resource builder, so that calls can be chained.</returns>
        public EfCoreResourceBuilder<TEntity> EnableMcp(
            Action<EfCoreResourceMcpBuilder<TEntity>>? configure = null
        )
        {
            ArgumentNullException.ThrowIfNull(resource);
            resource.Services.TryAddSingleton<EfCoreMcpMetadata<TEntity>>();
            resource.Services.TryAddScoped<EfCoreMcpResourceAdapter<TEntity>>();
            resource.Services.TryAddEnumerable(
                ServiceDescriptor.Scoped<IMcpResourceAdapter, EfCoreMcpResourceAdapter<TEntity>>()
            );
            resource.Services.TryAddEnumerable(
                ServiceDescriptor.Singleton<
                    IMcpResourceAdapterDescriptor,
                    EfCoreMcpAdapterDescriptor<TEntity>
                >()
            );

            if (configure is not null)
            {
                configure(new(resource.Services));
            }

            return resource;
        }
    }
}
