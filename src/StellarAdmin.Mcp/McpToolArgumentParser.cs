using System.Text.Json;

namespace StellarAdmin.Mcp;

internal static class McpToolArgumentParser
{
    public static string? GetString(
        IDictionary<string, JsonElement>? arguments,
        string name
    )
    {
        if (arguments is null || !arguments.TryGetValue(name, out var element))
        {
            return null;
        }

        return element.ValueKind switch
        {
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Number => element.GetRawText(),
            _ => null,
        };
    }

    public static int? GetInt(IDictionary<string, JsonElement>? arguments, string name)
    {
        if (arguments is null || !arguments.TryGetValue(name, out var element))
        {
            return null;
        }

        if (element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out var value))
        {
            return value;
        }

        return null;
    }

    public static IReadOnlyList<string>? GetStringArray(
        IDictionary<string, JsonElement>? arguments,
        string name
    )
    {
        if (
            arguments is null
            || !arguments.TryGetValue(name, out var element)
            || element.ValueKind != JsonValueKind.Array
        )
        {
            return null;
        }

        var list = new List<string>();
        foreach (var item in element.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String && item.GetString() is { } s)
            {
                list.Add(s);
            }
        }

        return list;
    }

    public static McpSortRequest? ParseSort(IDictionary<string, JsonElement>? arguments)
    {
        if (
            arguments is null
            || !arguments.TryGetValue("sort", out var element)
            || element.ValueKind != JsonValueKind.Object
        )
        {
            return null;
        }

        var field =
            element.TryGetProperty("field", out var f) && f.ValueKind == JsonValueKind.String
                ? f.GetString()
                : null;
        if (string.IsNullOrWhiteSpace(field))
        {
            return null;
        }

        var direction =
            element.TryGetProperty("direction", out var d) && d.ValueKind == JsonValueKind.String
                ? d.GetString()
                : null;

        return new(field, direction);
    }

    public static McpToolOutcome<IReadOnlyList<McpFilterCriterion>?> ParseFilters(
        IDictionary<string, JsonElement>? arguments
    )
    {
        if (
            arguments is null
            || !arguments.TryGetValue("filters", out var element)
            || element.ValueKind == JsonValueKind.Null
        )
        {
            return McpToolOutcome<IReadOnlyList<McpFilterCriterion>?>.Ok(null);
        }

        if (element.ValueKind != JsonValueKind.Array)
        {
            return McpToolOutcome<IReadOnlyList<McpFilterCriterion>?>.Fail(
                "invalid_filters",
                "The 'filters' argument must be an array of { field, op, value } objects."
            );
        }

        var list = new List<McpFilterCriterion>();
        foreach (var item in element.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                return McpToolOutcome<IReadOnlyList<McpFilterCriterion>?>.Fail(
                    "invalid_filters",
                    "Each entry in 'filters' must be an object with 'field' and 'op'."
                );
            }

            var field =
                item.TryGetProperty("field", out var f) && f.ValueKind == JsonValueKind.String
                    ? f.GetString()
                    : null;
            var op =
                item.TryGetProperty("op", out var o) && o.ValueKind == JsonValueKind.String
                    ? o.GetString()
                    : null;

            if (string.IsNullOrWhiteSpace(field) || string.IsNullOrWhiteSpace(op))
            {
                return McpToolOutcome<IReadOnlyList<McpFilterCriterion>?>.Fail(
                    "invalid_filters",
                    "Each entry in 'filters' requires non-empty string properties 'field' and 'op'."
                );
            }

            JsonElement? value = item.TryGetProperty("value", out var v) ? v.Clone() : null;
            list.Add(new(field, op, value));
        }

        return McpToolOutcome<IReadOnlyList<McpFilterCriterion>?>.Ok(list);
    }
}
