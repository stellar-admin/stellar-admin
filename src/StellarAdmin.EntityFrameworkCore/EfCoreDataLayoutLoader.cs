using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StellarAdmin.Resources;

namespace StellarAdmin.EntityFrameworkCore;

// Registers the handler, and creates the loader that reshapes the entities the scope and search select with it
internal static class EfCoreDataLayoutLoader
{
    public static ResourceDataLayoutLoader Create<TEntity, TItem, THandler>(
        IServiceCollection services
    )
        where TEntity : class
        where THandler : class, IEfCoreDataLayoutHandler<TEntity, TItem>
    {
        services.TryAddScoped<THandler>();

        return (provider, request, urls, cancellationToken) =>
            HandlerDataLayoutLoader.CreateModelAsync(
                ListAsync<TEntity, TItem, THandler>(provider, request, cancellationToken),
                request,
                urls
            );
    }

    public static ResourceTableLoader CreateTable<TEntity, TItem, THandler>(
        IServiceCollection services
    )
        where TEntity : class
        where THandler : class, IEfCoreDataLayoutHandler<TEntity, TItem>
    {
        services.TryAddScoped<THandler>();

        return (provider, request, cancellationToken) =>
            HandlerDataLayoutLoader.ListRowsAsync(
                ListAsync<TEntity, TItem, THandler>(provider, request, cancellationToken)
            );
    }

    private static async Task<ResourceListResult<TItem>> ListAsync<TEntity, TItem, THandler>(
        IServiceProvider provider,
        ResourceListRequest request,
        CancellationToken cancellationToken
    )
        where TEntity : class
        where THandler : class, IEfCoreDataLayoutHandler<TEntity, TItem>
    {
        var entities = await provider
            .GetRequiredService<EfCoreResourceDataSource<TEntity>>()
            .NarrowAsync(request, cancellationToken);

        return await provider
            .GetRequiredService<THandler>()
            .ListAsync(entities, request, cancellationToken);
    }
}
