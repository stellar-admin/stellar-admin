using Microsoft.Extensions.Options;
using StellarAdmin.Resources;

namespace StellarAdmin.EntityFrameworkCore;

internal sealed class EfCoreDeleteHandler<TEntity>(
    IServiceProvider services,
    EfCoreResourceDataSource<TEntity> dataSource,
    IOptions<EfCoreDeleteOptions<TEntity>> options
) : IResourceDeleteHandler<TEntity>
    where TEntity : class
{
    public Task<ResourceOperationResult> DeleteAsync(
        string id,
        CancellationToken cancellationToken
    ) => dataSource.DeleteAsync(id, options.Value.GetEvents(services), cancellationToken);
}
