using Microsoft.Extensions.DependencyInjection;

namespace StellarAdmin.Mcp.EntityFrameworkCore;

internal sealed class EfCoreMcpAdapterDescriptor<TEntity>(EfCoreMcpMetadata<TEntity> metadata)
    : IMcpResourceAdapterDescriptor
    where TEntity : class
{
    public string Slug => metadata.Slug;

    public IMcpResourceAdapter Resolve(IServiceProvider services) =>
        services.GetRequiredService<EfCoreMcpResourceAdapter<TEntity>>();
}
