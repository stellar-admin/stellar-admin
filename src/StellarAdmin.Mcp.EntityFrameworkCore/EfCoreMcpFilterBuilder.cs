using System.Globalization;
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
            IsNumeric(underlying)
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
                if (!TryConvertValue(element, underlying, out var converted, out var errorMessage))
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

        if (!TryConvertValue(value.Value, underlying, out var scalarValue, out var conversionError))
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

    internal static bool TryConvertValue(
        JsonElement element,
        Type targetType,
        out object? result,
        out string? error
    )
    {
        error = null;
        result = null;

        try
        {
            if (targetType == typeof(string))
            {
                if (element.ValueKind == JsonValueKind.String)
                {
                    result = element.GetString();
                    return true;
                }

                error = "Expected a string.";
                return false;
            }

            if (targetType == typeof(bool))
            {
                if (element.ValueKind is JsonValueKind.True or JsonValueKind.False)
                {
                    result = element.GetBoolean();
                    return true;
                }

                error = "Expected a boolean.";
                return false;
            }

            if (targetType == typeof(int))
            {
                if (element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out var v))
                {
                    result = v;
                    return true;
                }

                if (
                    element.ValueKind == JsonValueKind.String
                    && int.TryParse(
                        element.GetString(),
                        NumberStyles.Integer,
                        CultureInfo.InvariantCulture,
                        out v
                    )
                )
                {
                    result = v;
                    return true;
                }

                error = "Expected a 32-bit integer.";
                return false;
            }

            if (targetType == typeof(long))
            {
                if (element.ValueKind == JsonValueKind.Number && element.TryGetInt64(out var v))
                {
                    result = v;
                    return true;
                }

                if (
                    element.ValueKind == JsonValueKind.String
                    && long.TryParse(
                        element.GetString(),
                        NumberStyles.Integer,
                        CultureInfo.InvariantCulture,
                        out v
                    )
                )
                {
                    result = v;
                    return true;
                }

                error = "Expected a 64-bit integer.";
                return false;
            }

            if (targetType == typeof(short))
            {
                if (element.ValueKind == JsonValueKind.Number && element.TryGetInt16(out var v))
                {
                    result = v;
                    return true;
                }

                if (
                    element.ValueKind == JsonValueKind.String
                    && short.TryParse(
                        element.GetString(),
                        NumberStyles.Integer,
                        CultureInfo.InvariantCulture,
                        out v
                    )
                )
                {
                    result = v;
                    return true;
                }

                error = "Expected a 16-bit integer.";
                return false;
            }

            if (targetType == typeof(byte))
            {
                if (element.ValueKind == JsonValueKind.Number && element.TryGetByte(out var v))
                {
                    result = v;
                    return true;
                }

                if (
                    element.ValueKind == JsonValueKind.String
                    && byte.TryParse(
                        element.GetString(),
                        NumberStyles.Integer,
                        CultureInfo.InvariantCulture,
                        out v
                    )
                )
                {
                    result = v;
                    return true;
                }

                error = "Expected an unsigned 8-bit integer (0-255).";
                return false;
            }

            if (targetType == typeof(decimal))
            {
                if (element.ValueKind == JsonValueKind.Number && element.TryGetDecimal(out var v))
                {
                    result = v;
                    return true;
                }

                if (
                    element.ValueKind == JsonValueKind.String
                    && decimal.TryParse(
                        element.GetString(),
                        NumberStyles.Number,
                        CultureInfo.InvariantCulture,
                        out v
                    )
                )
                {
                    result = v;
                    return true;
                }

                error = "Expected a decimal number.";
                return false;
            }

            if (targetType == typeof(double))
            {
                if (element.ValueKind == JsonValueKind.Number && element.TryGetDouble(out var v))
                {
                    result = v;
                    return true;
                }

                error = "Expected a number.";
                return false;
            }

            if (targetType == typeof(float))
            {
                if (element.ValueKind == JsonValueKind.Number && element.TryGetSingle(out var v))
                {
                    result = v;
                    return true;
                }

                error = "Expected a number.";
                return false;
            }

            if (targetType == typeof(Guid))
            {
                if (
                    element.ValueKind == JsonValueKind.String
                    && Guid.TryParse(element.GetString(), out var guid)
                )
                {
                    result = guid;
                    return true;
                }

                error = "Expected a GUID string.";
                return false;
            }

            if (targetType == typeof(DateTime))
            {
                if (
                    element.ValueKind == JsonValueKind.String
                    && DateTime.TryParse(
                        element.GetString(),
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind,
                        out var dt
                    )
                )
                {
                    result = dt;
                    return true;
                }

                error = "Expected an ISO-8601 date-time string.";
                return false;
            }

            if (targetType == typeof(DateTimeOffset))
            {
                if (
                    element.ValueKind == JsonValueKind.String
                    && DateTimeOffset.TryParse(
                        element.GetString(),
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind,
                        out var dto
                    )
                )
                {
                    result = dto;
                    return true;
                }

                error = "Expected an ISO-8601 date-time string.";
                return false;
            }

            if (targetType == typeof(DateOnly))
            {
                if (
                    element.ValueKind == JsonValueKind.String
                    && DateOnly.TryParse(
                        element.GetString(),
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out var d
                    )
                )
                {
                    result = d;
                    return true;
                }

                error = "Expected an ISO-8601 date string (YYYY-MM-DD).";
                return false;
            }

            if (targetType == typeof(TimeOnly))
            {
                if (
                    element.ValueKind == JsonValueKind.String
                    && TimeOnly.TryParse(
                        element.GetString(),
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out var t
                    )
                )
                {
                    result = t;
                    return true;
                }

                error = "Expected an ISO-8601 time string (HH:mm:ss).";
                return false;
            }

            if (targetType.IsEnum)
            {
                if (
                    element.ValueKind == JsonValueKind.String
                    && Enum.TryParse(targetType, element.GetString(), ignoreCase: true, out var e)
                )
                {
                    result = e;
                    return true;
                }

                if (element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out var num))
                {
                    var boxed = Enum.ToObject(targetType, num);
                    if (Enum.IsDefined(targetType, boxed))
                    {
                        result = boxed;
                        return true;
                    }
                }

                var names = Enum.GetNames(targetType);
                error = $"Expected one of: {string.Join(", ", names)}.";
                return false;
            }
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }

        error = $"Filtering on type '{targetType.Name}' is not supported.";
        return false;
    }

    private static bool IsNumeric(Type type) =>
        type == typeof(int)
        || type == typeof(long)
        || type == typeof(short)
        || type == typeof(byte)
        || type == typeof(decimal)
        || type == typeof(double)
        || type == typeof(float);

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
