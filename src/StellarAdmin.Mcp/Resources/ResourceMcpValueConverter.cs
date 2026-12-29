using System.Globalization;
using System.Text.Json;
using StellarAdmin.Resources;

namespace StellarAdmin.Mcp;

internal static class ResourceMcpValueConverter
{
    internal static IReadOnlyList<ResourceFilterOperator> GetDefaultOperators(
        Type clrType,
        bool isNullable
    )
    {
        var underlying = Nullable.GetUnderlyingType(clrType) ?? clrType;
        var ops = new List<ResourceFilterOperator>
        {
            ResourceFilterOperator.Eq,
            ResourceFilterOperator.Neq,
        };

        if (underlying == typeof(string))
        {
            ops.AddRange([
                ResourceFilterOperator.Contains,
                ResourceFilterOperator.StartsWith,
                ResourceFilterOperator.EndsWith,
                ResourceFilterOperator.In,
            ]);
        }
        else if (underlying == typeof(bool))
        {
            // Eq / Neq only
        }
        else if (underlying.IsEnum)
        {
            ops.Add(ResourceFilterOperator.In);
        }
        else if (
            IsNumeric(underlying)
            || underlying == typeof(DateTime)
            || underlying == typeof(DateTimeOffset)
            || underlying == typeof(DateOnly)
            || underlying == typeof(TimeOnly)
        )
        {
            ops.AddRange([
                ResourceFilterOperator.Gt,
                ResourceFilterOperator.Gte,
                ResourceFilterOperator.Lt,
                ResourceFilterOperator.Lte,
                ResourceFilterOperator.In,
            ]);
        }
        else if (underlying == typeof(Guid))
        {
            ops.Add(ResourceFilterOperator.In);
        }

        if (isNullable)
        {
            ops.Add(ResourceFilterOperator.IsNull);
        }

        return ops;
    }

    internal static (string SchemaType, IReadOnlyList<string>? EnumValues) GetSchemaType(Type type)
    {
        if (type.IsEnum)
        {
            return ("enum", Enum.GetNames(type));
        }

        if (type == typeof(string))
        {
            return ("string", null);
        }

        if (type == typeof(bool))
        {
            return ("boolean", null);
        }

        if (
            type == typeof(int)
            || type == typeof(long)
            || type == typeof(short)
            || type == typeof(byte)
        )
        {
            return ("integer", null);
        }

        if (type == typeof(decimal) || type == typeof(double) || type == typeof(float))
        {
            return ("number", null);
        }

        if (type == typeof(Guid))
        {
            return ("uuid", null);
        }

        if (type == typeof(DateTime) || type == typeof(DateTimeOffset))
        {
            return ("datetime", null);
        }

        if (type == typeof(DateOnly))
        {
            return ("date", null);
        }

        if (type == typeof(TimeOnly))
        {
            return ("time", null);
        }

        return ("string", null);
    }

    internal static bool IsSupportedScalarType(Type clrType)
    {
        var underlying = Nullable.GetUnderlyingType(clrType) ?? clrType;
        return underlying == typeof(string)
            || underlying == typeof(bool)
            || IsNumeric(underlying)
            || underlying == typeof(Guid)
            || underlying == typeof(DateTime)
            || underlying == typeof(DateTimeOffset)
            || underlying == typeof(DateOnly)
            || underlying == typeof(TimeOnly)
            || underlying.IsEnum;
    }

    internal static string ToCamelPath(string path) =>
        string.Join(
            '.',
            path.Split('.').Select(segment => JsonNamingPolicy.CamelCase.ConvertName(segment))
        );

    internal static string ToOperatorString(ResourceFilterOperator op) =>
        op switch
        {
            ResourceFilterOperator.Eq => "eq",
            ResourceFilterOperator.Neq => "neq",
            ResourceFilterOperator.Contains => "contains",
            ResourceFilterOperator.StartsWith => "startsWith",
            ResourceFilterOperator.EndsWith => "endsWith",
            ResourceFilterOperator.Gt => "gt",
            ResourceFilterOperator.Gte => "gte",
            ResourceFilterOperator.Lt => "lt",
            ResourceFilterOperator.Lte => "lte",
            ResourceFilterOperator.In => "in",
            ResourceFilterOperator.IsNull => "isNull",
            _ => throw new ArgumentOutOfRangeException(nameof(op), op, "Unknown filter operator."),
        };

    internal static bool TryParseOperator(string op, out ResourceFilterOperator result)
    {
        switch (op.Trim())
        {
            case "eq":
                result = ResourceFilterOperator.Eq;
                return true;
            case "neq":
                result = ResourceFilterOperator.Neq;
                return true;
            case "contains":
                result = ResourceFilterOperator.Contains;
                return true;
            case "startsWith":
                result = ResourceFilterOperator.StartsWith;
                return true;
            case "endsWith":
                result = ResourceFilterOperator.EndsWith;
                return true;
            case "gt":
                result = ResourceFilterOperator.Gt;
                return true;
            case "gte":
                result = ResourceFilterOperator.Gte;
                return true;
            case "lt":
                result = ResourceFilterOperator.Lt;
                return true;
            case "lte":
                result = ResourceFilterOperator.Lte;
                return true;
            case "in":
                result = ResourceFilterOperator.In;
                return true;
            case "isNull":
                result = ResourceFilterOperator.IsNull;
                return true;
            default:
                result = default;
                return false;
        }
    }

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

                error = "Expected an 8-bit unsigned integer.";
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

        error = $"Values of type '{targetType.Name}' are not supported.";
        return false;
    }

    internal static bool IsNumeric(Type type) =>
        type == typeof(int)
        || type == typeof(long)
        || type == typeof(short)
        || type == typeof(byte)
        || type == typeof(decimal)
        || type == typeof(double)
        || type == typeof(float);
}
