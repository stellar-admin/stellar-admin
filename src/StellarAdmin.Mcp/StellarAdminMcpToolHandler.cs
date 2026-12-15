using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace StellarAdmin.Mcp;

internal static class StellarAdminMcpToolHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false,
    };

    private static readonly ToolAnnotations ReadOnlyAnnotations = new()
    {
        ReadOnlyHint = true,
        DestructiveHint = false,
        IdempotentHint = true,
        OpenWorldHint = false,
    };

    internal static async ValueTask<ListToolsResult> ListToolsAsync(
        RequestContext<ListToolsRequestParams> context,
        CancellationToken cancellationToken
    )
    {
        var services = context.Services;
        var adapters = await GetAuthorizedAdaptersAsync(services, cancellationToken);
        var resourceSlugs = adapters.Select(a => a.Slug).OrderBy(s => s, StringComparer.Ordinal).ToArray();

        var tools = new List<Tool>
        {
            new()
            {
                Name = "list_resources",
                Title = "List admin resources",
                Description =
                    "Lists all StellarAdmin resources available to the current user, with their slugs, labels, descriptions, and capabilities. Call this first to discover which resources exist.",
                Annotations = ReadOnlyAnnotations,
                InputSchema = ToJsonElement(
                    new JsonObject
                    {
                        ["type"] = "object",
                        ["properties"] = new JsonObject(),
                        ["additionalProperties"] = false,
                    }
                ),
            },
            new()
            {
                Name = "describe_resource",
                Title = "Describe an admin resource",
                Description =
                    "Returns the schema and query capabilities for a single resource: fields (types, nullability, enum values, reference targets, filterable operators, sortable flags), named scopes, search support, and paging limits. Call this before filtering or sorting a resource.",
                Annotations = ReadOnlyAnnotations,
                InputSchema = BuildResourceSchema(
                    resourceSlugs,
                    new JsonObject(),
                    required: ["resource"]
                ),
            },
            new()
            {
                Name = "list_records",
                Title = "List and filter records",
                Description =
                    "Queries records for a resource with optional named scope, free-text search, flat AND-ed field filters, sorting, field projection, and pagination. Call describe_resource first to inspect valid scopes, filterable fields, operators, and sortable fields.",
                Annotations = ReadOnlyAnnotations,
                InputSchema = BuildListRecordsSchema(resourceSlugs),
            },
            new()
            {
                Name = "get_record",
                Title = "Get a single record",
                Description =
                    "Fetches a single record by its resource slug and key, returning all configured MCP fields along with its record title and shallow { key, title } references.",
                Annotations = ReadOnlyAnnotations,
                InputSchema = BuildResourceSchema(
                    resourceSlugs,
                    new JsonObject
                    {
                        ["key"] = new JsonObject
                        {
                            ["type"] = "string",
                            ["description"] = "The record's primary key as a string.",
                        },
                    },
                    required: ["resource", "key"]
                ),
            },
        };

        return new ListToolsResult { Tools = tools };
    }

    internal static async ValueTask<CallToolResult> CallToolAsync(
        RequestContext<CallToolRequestParams> context,
        CancellationToken cancellationToken
    )
    {
        var toolName = context.Params?.Name;
        var arguments = context.Params?.Arguments;
        var services = context.Services;

        var adapters = await GetAuthorizedAdaptersAsync(services, cancellationToken);

        return toolName switch
        {
            "list_resources" => HandleListResources(adapters),
            "describe_resource" => HandleDescribeResource(adapters, arguments),
            "list_records" => await HandleListRecordsAsync(adapters, arguments, cancellationToken),
            "get_record" => await HandleGetRecordAsync(adapters, arguments, cancellationToken),
            _ => ErrorResult(
                "unknown_tool",
                $"Unknown tool '{toolName}'.",
                "Available tools: list_resources, describe_resource, list_records, get_record."
            ),
        };
    }

    private static CallToolResult HandleListResources(IReadOnlyList<IMcpResourceAdapter> adapters)
    {
        var summaries = adapters
            .OrderBy(a => a.Slug, StringComparer.Ordinal)
            .Select(a => new McpResourceSummary(
                a.Slug,
                a.SingularLabel,
                a.PluralLabel,
                a.Description,
                new(Read: true, Create: false, Update: false, Delete: false)
            ))
            .ToArray();

        return SuccessResult(new { resources = summaries });
    }

    private static CallToolResult HandleDescribeResource(
        IReadOnlyList<IMcpResourceAdapter> adapters,
        IDictionary<string, JsonElement>? arguments
    )
    {
        var adapterOutcome = ResolveAdapter(adapters, arguments);
        if (!adapterOutcome.IsSuccess)
        {
            return ErrorResult(adapterOutcome.Error!);
        }

        return SuccessResult(adapterOutcome.Value!.Describe());
    }

    private static async Task<CallToolResult> HandleListRecordsAsync(
        IReadOnlyList<IMcpResourceAdapter> adapters,
        IDictionary<string, JsonElement>? arguments,
        CancellationToken cancellationToken
    )
    {
        var adapterOutcome = ResolveAdapter(adapters, arguments);
        if (!adapterOutcome.IsSuccess)
        {
            return ErrorResult(adapterOutcome.Error!);
        }

        var scope = GetString(arguments, "scope");
        var search = GetString(arguments, "search");
        var page = GetInt(arguments, "page");
        var pageSize = GetInt(arguments, "pageSize");
        var fields = GetStringArray(arguments, "fields");
        var sort = ParseSort(arguments);

        var filtersOutcome = ParseFilters(arguments);
        if (!filtersOutcome.IsSuccess)
        {
            return ErrorResult(filtersOutcome.Error!);
        }

        var request = new McpListRequest(
            scope,
            search,
            filtersOutcome.Value,
            sort,
            fields,
            page,
            pageSize
        );
        var outcome = await adapterOutcome.Value!.ListAsync(request, cancellationToken);

        return outcome.IsSuccess ? SuccessResult(outcome.Value!) : ErrorResult(outcome.Error!);
    }

    private static async Task<CallToolResult> HandleGetRecordAsync(
        IReadOnlyList<IMcpResourceAdapter> adapters,
        IDictionary<string, JsonElement>? arguments,
        CancellationToken cancellationToken
    )
    {
        var adapterOutcome = ResolveAdapter(adapters, arguments);
        if (!adapterOutcome.IsSuccess)
        {
            return ErrorResult(adapterOutcome.Error!);
        }

        var key = GetString(arguments, "key");
        if (string.IsNullOrWhiteSpace(key))
        {
            return ErrorResult(
                "missing_key",
                "The 'key' argument is required for get_record.",
                "Pass the record's 'key' string from list_records."
            );
        }

        var outcome = await adapterOutcome.Value!.GetAsync(key, cancellationToken);

        return outcome.IsSuccess ? SuccessResult(outcome.Value!) : ErrorResult(outcome.Error!);
    }

    private static McpToolOutcome<IMcpResourceAdapter> ResolveAdapter(
        IReadOnlyList<IMcpResourceAdapter> adapters,
        IDictionary<string, JsonElement>? arguments
    )
    {
        var resource = GetString(arguments, "resource");
        if (string.IsNullOrWhiteSpace(resource))
        {
            var slugs = adapters.Select(a => a.Slug).OrderBy(s => s, StringComparer.Ordinal);
            return McpToolOutcome<IMcpResourceAdapter>.Fail(
                "missing_resource",
                "The 'resource' argument is required.",
                $"Available resources: {string.Join(", ", slugs)}."
            );
        }

        var adapter = adapters.FirstOrDefault(a =>
            string.Equals(a.Slug, resource.Trim(), StringComparison.OrdinalIgnoreCase)
        );
        if (adapter is null)
        {
            var slugs = adapters.Select(a => a.Slug).OrderBy(s => s, StringComparer.Ordinal);
            return McpToolOutcome<IMcpResourceAdapter>.Fail(
                "unknown_resource",
                $"Unknown or unauthorized resource '{resource}'.",
                $"Available resources: {string.Join(", ", slugs)}."
            );
        }

        return McpToolOutcome<IMcpResourceAdapter>.Ok(adapter);
    }

    private static async Task<IReadOnlyList<IMcpResourceAdapter>> GetAuthorizedAdaptersAsync(
        IServiceProvider? services,
        CancellationToken cancellationToken
    )
    {
        if (services is null)
        {
            return [];
        }

        var httpContext = services.GetService<IHttpContextAccessor>()?.HttpContext;
        var user = httpContext?.User ?? new ClaimsPrincipal(new ClaimsIdentity());
        var authorizationService = services.GetService<IAuthorizationService>();
        var adapters = services.GetServices<IMcpResourceAdapter>();

        var authorized = new List<IMcpResourceAdapter>();
        foreach (var adapter in adapters)
        {
            if (
                authorizationService is null
                || await adapter.AuthorizeAsync(user, authorizationService, cancellationToken)
            )
            {
                authorized.Add(adapter);
            }
        }

        return authorized;
    }

    private static JsonElement BuildResourceSchema(
        string[] resourceSlugs,
        JsonObject extraProperties,
        string[] required
    )
    {
        var properties = new JsonObject { ["resource"] = BuildResourceProperty(resourceSlugs) };
        foreach (var (key, value) in extraProperties)
        {
            properties[key] = value?.DeepClone();
        }

        var reqArray = new JsonArray();
        foreach (var r in required)
        {
            reqArray.Add(r);
        }

        return ToJsonElement(
            new JsonObject
            {
                ["type"] = "object",
                ["properties"] = properties,
                ["required"] = reqArray,
                ["additionalProperties"] = false,
            }
        );
    }

    private static JsonElement BuildListRecordsSchema(string[] resourceSlugs)
    {
        var properties = new JsonObject
        {
            ["resource"] = BuildResourceProperty(resourceSlugs),
            ["scope"] = new JsonObject
            {
                ["type"] = "string",
                ["description"] = "Optional named scope key from describe_resource.",
            },
            ["search"] = new JsonObject
            {
                ["type"] = "string",
                ["description"] = "Optional free-text search term (when search is enabled on the resource).",
            },
            ["filters"] = new JsonObject
            {
                ["type"] = "array",
                ["description"] = "Optional list of field filters combined with logical AND.",
                ["items"] = new JsonObject
                {
                    ["type"] = "object",
                    ["properties"] = new JsonObject
                    {
                        ["field"] = new JsonObject
                        {
                            ["type"] = "string",
                            ["description"] = "Filterable field name from describe_resource.",
                        },
                        ["op"] = new JsonObject
                        {
                            ["type"] = "string",
                            ["enum"] = new JsonArray(
                                "eq",
                                "neq",
                                "gt",
                                "gte",
                                "lt",
                                "lte",
                                "contains",
                                "startsWith",
                                "endsWith",
                                "in",
                                "isNull"
                            ),
                            ["description"] = "Comparison operator supported by the field.",
                        },
                        ["value"] = new JsonObject
                        {
                            ["description"] = "Value to compare against (or array of values for 'in', boolean for 'isNull').",
                        },
                    },
                    ["required"] = new JsonArray("field", "op"),
                    ["additionalProperties"] = false,
                },
            },
            ["sort"] = new JsonObject
            {
                ["type"] = "object",
                ["description"] = "Optional sort specification.",
                ["properties"] = new JsonObject
                {
                    ["field"] = new JsonObject
                    {
                        ["type"] = "string",
                        ["description"] = "Sortable field name from describe_resource.",
                    },
                    ["direction"] = new JsonObject
                    {
                        ["type"] = "string",
                        ["enum"] = new JsonArray("asc", "desc"),
                        ["description"] = "Sort direction (default 'asc').",
                    },
                },
                ["required"] = new JsonArray("field"),
                ["additionalProperties"] = false,
            },
            ["fields"] = new JsonObject
            {
                ["type"] = "array",
                ["items"] = new JsonObject { ["type"] = "string" },
                ["description"] = "Optional list of field names to include in each returned record.",
            },
            ["page"] = new JsonObject
            {
                ["type"] = "integer",
                ["minimum"] = 1,
                ["description"] = "1-based page number (default 1).",
            },
            ["pageSize"] = new JsonObject
            {
                ["type"] = "integer",
                ["minimum"] = 1,
                ["description"] = "Number of records per page (capped at the resource's maxPageSize).",
            },
        };

        return ToJsonElement(
            new JsonObject
            {
                ["type"] = "object",
                ["properties"] = properties,
                ["required"] = new JsonArray("resource"),
                ["additionalProperties"] = false,
            }
        );
    }

    private static JsonObject BuildResourceProperty(string[] resourceSlugs)
    {
        var prop = new JsonObject
        {
            ["type"] = "string",
            ["description"] = "The resource slug (from list_resources).",
        };

        if (resourceSlugs.Length > 0)
        {
            var enumArray = new JsonArray();
            foreach (var slug in resourceSlugs)
            {
                enumArray.Add(slug);
            }

            prop["enum"] = enumArray;
        }

        return prop;
    }

    private static string? GetString(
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

    private static int? GetInt(IDictionary<string, JsonElement>? arguments, string name)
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

    private static IReadOnlyList<string>? GetStringArray(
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

    private static McpSortRequest? ParseSort(IDictionary<string, JsonElement>? arguments)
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

    private static McpToolOutcome<IReadOnlyList<McpFilterCriterion>?> ParseFilters(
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

    private static CallToolResult SuccessResult(object payload) =>
        new()
        {
            IsError = false,
            Content =
            [
                new TextContentBlock { Text = JsonSerializer.Serialize(payload, JsonOptions) },
            ],
        };

    private static CallToolResult ErrorResult(McpError error) =>
        new()
        {
            IsError = true,
            Content =
            [
                new TextContentBlock { Text = JsonSerializer.Serialize(error, JsonOptions) },
            ],
        };

    private static CallToolResult ErrorResult(string code, string message, string? hint = null) =>
        ErrorResult(new McpError(code, message, hint));

    private static JsonElement ToJsonElement(JsonNode node) =>
        JsonSerializer.SerializeToElement(node);
}
