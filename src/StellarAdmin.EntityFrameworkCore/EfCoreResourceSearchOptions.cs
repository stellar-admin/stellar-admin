using System.Linq.Expressions;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.EntityFrameworkCore;

internal sealed class EfCoreResourceSearchOptions<TEntity> : ResourceSearchOptions
    where TEntity : class
{
    public required Func<string, Expression<Func<TEntity, bool>>> Predicate { get; init; }
}
