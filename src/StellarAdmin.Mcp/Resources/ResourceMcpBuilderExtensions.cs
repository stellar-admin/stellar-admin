using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StellarAdmin.Resources.Builders;

namespace StellarAdmin.Mcp;

/// <summary>
///     Extension methods for enabling MCP on non-EF Core StellarAdmin resources.
/// </summary>
public static class ResourceMcpBuilderExtensions
{
    extension<TResource>(ResourceBuilder<TResource> resource)
        where TResource : class
    {
        /// <summary>
        ///     Exposes this resource through the StellarAdmin MCP server (read-only by default).
        /// </summary>
        /// <param name="configure">An optional delegate that configures MCP fields, scopes, search, mutations, and authorization.</param>
        /// <returns>The resource builder, so that calls can be chained.</returns>
        public ResourceBuilder<TResource> EnableMcp(
            Action<ResourceMcpBuilder<TResource>>? configure = null
        )
        {
            ArgumentNullException.ThrowIfNull(resource);
            resource.Services.TryAddSingleton<ResourceMcpMetadata<TResource>>();
            resource.Services.TryAddScoped<ResourceMcpAdapter<TResource>>();
            resource.Services.TryAddEnumerable(
                ServiceDescriptor.Scoped<IMcpResourceAdapter, ResourceMcpAdapter<TResource>>()
            );
            resource.Services.TryAddEnumerable(
                ServiceDescriptor.Singleton<
                    IMcpResourceAdapterDescriptor,
                    ResourceMcpAdapterDescriptor<TResource>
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
