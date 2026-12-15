using System.Linq.Expressions;
using StellarAdmin.Resources;

namespace StellarAdmin.EntityFrameworkCore;

internal static class EfCoreOrdering
{
    internal static IOrderedQueryable<TEntity> Order<TEntity>(
        IQueryable<TEntity> query,
        LambdaExpression selector,
        ResourceSortDirection direction
    ) =>
        Order(
            query,
            selector,
            direction == ResourceSortDirection.Descending
                ? nameof(Queryable.OrderByDescending)
                : nameof(Queryable.OrderBy)
        );

    internal static IOrderedQueryable<TEntity> Order<TEntity>(
        IQueryable<TEntity> query,
        LambdaExpression selector,
        string method
    ) =>
        (IOrderedQueryable<TEntity>)
            query.Provider.CreateQuery<TEntity>(
                Expression.Call(
                    typeof(Queryable),
                    method,
                    [typeof(TEntity), selector.ReturnType],
                    query.Expression,
                    Expression.Quote(selector)
                )
            );
}
