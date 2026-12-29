using System.Linq.Expressions;
using System.Reflection;
using System.Text.Json;
using StellarAdmin.Resources;

namespace StellarAdmin.Mcp.EntityFrameworkCore;

internal static class EfCoreMcpFilterBuilder
{
    private static readonly MethodInfo StringContainsMethod = typeof(string).GetMethod(
        nameof(string.Contains),
        [typeof(string)]
    )!;

    private static readonly MethodInfo StringStartsWithMethod = typeof(string).GetMethod(
        nameof(string.StartsWith),
        [typeof(string)]
    )!;

    private static readonly MethodInfo StringEndsWithMethod = typeof(string).GetMethod(
        nameof(string.EndsWith),
        [typeof(string)]
    )!;

    internal static IReadOnlyList<string> GetAllowedOperators(Type clrType, bool isNullable)
    {
        var underlying = Nullable.GetUnderlyingType(clrType) ?? clrType;
        var ops = new List<string> { "eq", "neq" };

        if (underlying == typeof(string))
        {
            ops.AddRange(["contains", "startsWith", "endsWith", "in"]);
        }
        else if (underlying == typeof(bool))
        {
            // eq / neq only
        }
        else if (underlying.IsEnum)
        {
            ops.Add("in");
        }
        else if (
            ResourceMcpValueConverter.IsNumeric(underlying)
            || underlying == typeof(DateTime)
            || underlying == typeof(DateTimeOffset)
            || underlying == typeof(DateOnly)
            || underlying == typeof(TimeOnly)
        )
        {
            ops.AddRange(["gt", "gte", "lt", "lte", "in"]);
        }
        else if (underlying == typeof(Guid))
        {
            ops.Add("in");
        }

        if (isNullable)
        {
            ops.Add("isNull");
        }

        return ops;
    }

    internal static IReadOnlyList<string> ResolveAllowedOperators(
        Type clrType,
        bool isNullable,
        IReadOnlyList<ResourceFilterOperator>? configured
    )
    {
        var supported = GetAllowedOperators(clrType, isNullable);
        if (configured is not { Count: > 0 })
        {
            return supported;
        }

        var supportedSet = new HashSet<string>(supported, StringComparer.Ordinal);
        var resolved = new List<string>(configured.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var op in configured)
        {
            var name = ResourceMcpValueConverter.ToOperatorString(op);
            if (supportedSet.Contains(name) && seen.Add(name))
            {
                resolved.Add(name);
            }
        }

        return resolved;
    }

    internal static McpToolOutcome<Expression<Func<TEntity, bool>>> BuildPredicate<TEntity>(
        IReadOnlyList<PropertyInfo> propertyPath,
        string fieldName,
        string op,
        JsonElement? value,
        bool isNullable,
        IReadOnlyList<string>? allowedOperators = null
    )
    {
        var propertyType = propertyPath[^1].PropertyType;
        var allowedOps = allowedOperators ?? GetAllowedOperators(propertyType, isNullable);
        var normalizedOp = op.Trim();

        if (!allowedOps.Contains(normalizedOp, StringComparer.Ordinal))
        {
            return McpToolOutcome<Expression<Func<TEntity, bool>>>.Fail(
                "invalid_filter_operator",
                $"Operator '{op}' is not supported on field '{fieldName}'.",
                $"Allowed operators for '{fieldName}': {string.Join(", ", allowedOps)}."
            );
        }

        var parameter = Expression.Parameter(typeof(TEntity), "entity");
        Expression member = parameter;
        foreach (var property in propertyPath)
        {
            member = Expression.Property(member, property);
        }

        if (normalizedOp == "isNull")
        {
            if (
                value is null
                || value.Value.ValueKind is not (JsonValueKind.True or JsonValueKind.False)
            )
            {
                return McpToolOutcome<Expression<Func<TEntity, bool>>>.Fail(
                    "invalid_filter_value",
                    $"Operator 'isNull' on field '{fieldName}' requires a boolean value (true or false)."
                );
            }

            var expectNull = value.Value.GetBoolean();
            var nullConstant = Expression.Constant(null, propertyType);
            var body = expectNull
                ? Expression.Equal(member, nullConstant)
                : Expression.NotEqual(member, nullConstant);
            return McpToolOutcome<Expression<Func<TEntity, bool>>>.Ok(
                Expression.Lambda<Func<TEntity, bool>>(body, parameter)
            );
        }

        var underlying = Nullable.GetUnderlyingType(propertyType) ?? propertyType;

        if (normalizedOp == "in")
        {
            if (value is null || value.Value.ValueKind != JsonValueKind.Array)
            {
                return McpToolOutcome<Expression<Func<TEntity, bool>>>.Fail(
                    "invalid_filter_value",
                    $"Operator 'in' on field '{fieldName}' requires a JSON array of values."
                );
            }

            var items = new List<object?>();
            foreach (var element in value.Value.EnumerateArray())
            {
                if (
                    !ResourceMcpValueConverter.TryConvertValue(
                        element,
                        underlying,
                        out var converted,
                        out var errorMessage
                    )
                )
                {
                    return McpToolOutcome<Expression<Func<TEntity, bool>>>.Fail(
                        "invalid_filter_value",
                        $"Invalid value in 'in' filter for field '{fieldName}': {errorMessage}"
                    );
                }

                items.Add(converted);
            }

            var typedArray = Array.CreateInstance(propertyType, items.Count);
            for (var i = 0; i < items.Count; i++)
            {
                typedArray.SetValue(items[i], i);
            }

            var containsCall = Expression.Call(
                typeof(Enumerable),
                nameof(Enumerable.Contains),
                [propertyType],
                Parameterize(typedArray, propertyType.MakeArrayType()),
                member
            );

            return McpToolOutcome<Expression<Func<TEntity, bool>>>.Ok(
                Expression.Lambda<Func<TEntity, bool>>(containsCall, parameter)
            );
        }

        if (value is null || value.Value.ValueKind == JsonValueKind.Null)
        {
            if (normalizedOp is "eq" or "neq" && isNullable)
            {
                var nullConstant = Expression.Constant(null, propertyType);
                var body =
                    normalizedOp == "eq"
                        ? Expression.Equal(member, nullConstant)
                        : Expression.NotEqual(member, nullConstant);
                return McpToolOutcome<Expression<Func<TEntity, bool>>>.Ok(
                    Expression.Lambda<Func<TEntity, bool>>(body, parameter)
                );
            }

            return McpToolOutcome<Expression<Func<TEntity, bool>>>.Fail(
                "invalid_filter_value",
                $"Filter '{fieldName}' with operator '{normalizedOp}' requires a non-null value."
            );
        }

        if (
            !ResourceMcpValueConverter.TryConvertValue(
                value.Value,
                underlying,
                out var scalarValue,
                out var conversionError
            )
        )
        {
            return McpToolOutcome<Expression<Func<TEntity, bool>>>.Fail(
                "invalid_filter_value",
                $"Invalid value for field '{fieldName}': {conversionError}"
            );
        }

        var parameterized = Parameterize(scalarValue!, propertyType);

        Expression comparison = normalizedOp switch
        {
            "eq" => Expression.Equal(member, parameterized),
            "neq" => Expression.NotEqual(member, parameterized),
            "gt" => Expression.GreaterThan(member, parameterized),
            "gte" => Expression.GreaterThanOrEqual(member, parameterized),
            "lt" => Expression.LessThan(member, parameterized),
            "lte" => Expression.LessThanOrEqual(member, parameterized),
            "contains" => BuildStringCall(member, StringContainsMethod, parameterized),
            "startsWith" => BuildStringCall(member, StringStartsWithMethod, parameterized),
            "endsWith" => BuildStringCall(member, StringEndsWithMethod, parameterized),
            _ => throw new InvalidOperationException($"Unsupported operator '{normalizedOp}'."),
        };

        return McpToolOutcome<Expression<Func<TEntity, bool>>>.Ok(
            Expression.Lambda<Func<TEntity, bool>>(comparison, parameter)
        );
    }

    private static Expression BuildStringCall(
        Expression member,
        MethodInfo method,
        Expression argument
    ) =>
        Expression.AndAlso(
            Expression.NotEqual(member, Expression.Constant(null, typeof(string))),
            Expression.Call(member, method, argument)
        );

    // Closure-captured parameter box so EF Core emits SQL parameters instead of inline literals
    private static MemberExpression Parameterize(object value, Type type)
    {
        var boxType = typeof(ValueBox<>).MakeGenericType(type);
        var box = Activator.CreateInstance(boxType, value)!;

        return Expression.Property(
            Expression.Constant(box, boxType),
            nameof(ValueBox<object>.Value)
        );
    }

    private sealed class ValueBox<T>(T value)
    {
        public T Value { get; } = value;
    }
}
