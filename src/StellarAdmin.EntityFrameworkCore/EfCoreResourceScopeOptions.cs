using System.Linq.Expressions;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.EntityFrameworkCore;

internal sealed class EfCoreResourceScopeOptions<TEntity> : ResourceScopeOptions
    where TEntity : class
{
    public Expression<Func<TEntity, bool>>? Predicate { get; init; }
}
