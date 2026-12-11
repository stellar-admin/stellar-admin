using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace StellarAdmin.EntityFrameworkCore;

// Projects the entity with the resource ID; null when the ID is not a valid key or the entity does not exist
internal static class EfCoreRowDetailLoader
{
    public static Func<IServiceProvider, string, CancellationToken, Task<object?>> Create<
        TEntity,
        TModel
    >(Expression<Func<TEntity, TModel>> select)
        where TEntity : class =>
        async (services, key, cancellationToken) =>
        {
            var db = services.GetRequiredService<EfCoreContexts>().Get<TEntity>(services);
            if (!EfCoreResourceKey.TryCreatePredicate<TEntity>(db, key, out var predicate))
            {
                return null;
            }

            var query = await services
                .GetRequiredService<IOptions<EfCoreResourceOptions<TEntity>>>()
                .Value.QueryAsync(
                    db,
                    services,
                    db.Set<TEntity>().AsNoTracking(),
                    EfCoreQueryKind.Read,
                    cancellationToken
                );

            // A list distinguishes a missing entity from a projection to a default value
            var models = await query
                .Where(predicate)
                .Select(select)
                .Take(1)
                .ToListAsync(cancellationToken);

            return models.Count == 0 ? null : models[0];
        };
}
