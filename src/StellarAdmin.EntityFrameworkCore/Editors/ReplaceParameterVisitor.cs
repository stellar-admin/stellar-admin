using System.Linq.Expressions;

namespace StellarAdmin.EntityFrameworkCore;

internal sealed class ReplaceParameterVisitor(ParameterExpression source, Expression target)
    : ExpressionVisitor
{
    internal static Expression Rebind(LambdaExpression selector, ParameterExpression entity) =>
        new ReplaceParameterVisitor(selector.Parameters[0], entity).Visit(selector.Body)!;

    internal static Expression RebindOrNull(
        LambdaExpression? selector,
        ParameterExpression entity
    ) => selector is null ? Expression.Constant(null, typeof(string)) : Rebind(selector, entity);

    protected override Expression VisitParameter(ParameterExpression node) =>
        node == source ? target : base.VisitParameter(node);
}
