using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Protocol;

namespace StellarAdmin.Mcp;

internal static class McpToolSchemas
{
    private static readonly ToolAnnotations ReadOnlyAnnotations = new()
    {
        ReadOnlyHint = true,
        DestructiveHint = false,
        IdempotentHint = true,
        OpenWorldHint = false,
    };

    private static readonly ToolAnnotations WriteAnnotations = new()
    {
        ReadOnlyHint = false,
        DestructiveHint = false,
        IdempotentHint = false,
        OpenWorldHint = false,
    };

    private static readonly ToolAnnotations CancelAnnotations = new()
    {
        ReadOnlyHint = false,
        DestructiveHint = false,
        IdempotentHint = true,
        OpenWorldHint = false,
    };

    private static readonly ToolAnnotations DestructiveAnnotations = new()
    {
        ReadOnlyHint = false,
        DestructiveHint = true,
        IdempotentHint = false,
        OpenWorldHint = false,
    };

    private static readonly Tool ListResourcesTool = new()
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
    };

    private static readonly Tool GetChangeRequestTool = new()
    {
        Name = "get_change_request",
        Title = "Get a staged change request",
        Description =
            "Checks the current status and review outcome of a staged change request returned by create_record, update_record, or delete_record. Change requests can only be approved or declined by a human reviewer in the admin panel.",
        Annotations = ReadOnlyAnnotations,
        InputSchema = ToJsonElement(
            new JsonObject
            {
                ["type"] = "object",
                ["properties"] = new JsonObject
                {
                    ["id"] = new JsonObject
                    {
                        ["type"] = "string",
                        ["description"] = "The changeRequestId returned when the mutation was staged.",
                    },
                },
                ["required"] = new JsonArray("id"),
                ["additionalProperties"] = false,
            }
        ),
    };

    private static readonly Tool CancelChangeRequestTool = new()
    {
        Name = "cancel_change_request",
        Title = "Cancel a pending change request",
        Description =
            "Cancels a pending staged change request before a human reviewer acts on it.",
        Annotations = CancelAnnotations,
        InputSchema = ToJsonElement(
            new JsonObject
            {
                ["type"] = "object",
                ["properties"] = new JsonObject
                {
                    ["id"] = new JsonObject
                    {
                        ["type"] = "string",
                        ["description"] = "The changeRequestId of the pending change request to cancel.",
                    },
                },
                ["required"] = new JsonArray("id"),
                ["additionalProperties"] = false,
            }
        ),
    };

    public static List<Tool> BuildTools(
        string[] resourceSlugs,
        string[] createSlugs,
        string[] updateSlugs,
        string[] deleteSlugs,
        bool hasApprovals
    )
    {
        var tools = new List<Tool>
        {
            ListResourcesTool,
            new()
            {
                Name = "describe_resource",
                Title = "Describe an admin resource",
                Description =
                    "Returns the schema and capabilities for a single resource: fields (types, nullability, enum values, reference targets, filterable operators, sortable flags), named scopes, search support, paging limits, and writable create/update field schemas when enabled. Call this before filtering, sorting, or mutating a resource.",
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

        if (createSlugs.Length > 0)
        {
            tools.Add(
                new()
                {
                    Name = "create_record",
                    Title = "Create a record",
                    Description =
                        "Creates a new record on a resource that allows MCP creation. Call describe_resource first to inspect the allowed create fields, types, required properties, and whether approval or a reason is required. Operations requiring approval return status 'pending_approval' with a changeRequestId and reviewUrl.",
                    Annotations = WriteAnnotations,
                    InputSchema = BuildResourceSchema(
                        createSlugs,
                        new JsonObject
                        {
                            ["values"] = new JsonObject
                            {
                                ["type"] = "object",
                                ["description"] = "Field name/value pairs to set on the new record (camelCase field names from describe_resource.create.fields).",
                            },
                            ["reason"] = new JsonObject
                            {
                                ["type"] = "string",
                                ["description"] = "Optional explanation of why this record is being created. Required when describe_resource.create.requireReason is true.",
                            },
                        },
                        required: ["resource", "values"]
                    ),
                }
            );
        }

        if (updateSlugs.Length > 0)
        {
            tools.Add(
                new()
                {
                    Name = "update_record",
                    Title = "Update a record",
                    Description =
                        "Updates an existing record using patch semantics (only supplied allowlisted fields are modified). Call describe_resource first to inspect allowed update fields and whether approval or a reason is required. Operations requiring approval return status 'pending_approval' with a changeRequestId and reviewUrl.",
                    Annotations = WriteAnnotations,
                    InputSchema = BuildResourceSchema(
                        updateSlugs,
                        new JsonObject
                        {
                            ["key"] = new JsonObject
                            {
                                ["type"] = "string",
                                ["description"] = "The record's primary key as a string.",
                            },
                            ["values"] = new JsonObject
                            {
                                ["type"] = "object",
                                ["description"] = "Field name/value pairs to patch on the record (camelCase field names from describe_resource.update.fields).",
                            },
                            ["reason"] = new JsonObject
                            {
                                ["type"] = "string",
                                ["description"] = "Optional explanation of why this update is being proposed. Required when describe_resource.update.requireReason is true.",
                            },
                        },
                        required: ["resource", "key", "values"]
                    ),
                }
            );
        }

        if (deleteSlugs.Length > 0)
        {
            tools.Add(
                new()
                {
                    Name = "delete_record",
                    Title = "Delete a record",
                    Description =
                        "Deletes a single record by its resource slug and key on a resource that explicitly allows MCP deletion. Operations requiring approval return status 'pending_approval' with a changeRequestId and reviewUrl.",
                    Annotations = DestructiveAnnotations,
                    InputSchema = BuildResourceSchema(
                        deleteSlugs,
                        new JsonObject
                        {
                            ["key"] = new JsonObject
                            {
                                ["type"] = "string",
                                ["description"] = "The record's primary key as a string.",
                            },
                            ["reason"] = new JsonObject
                            {
                                ["type"] = "string",
                                ["description"] = "Optional explanation of why this record is being deleted. Required when describe_resource.delete.requireReason is true.",
                            },
                        },
                        required: ["resource", "key"]
                    ),
                }
            );
        }

        if (hasApprovals)
        {
            tools.Add(GetChangeRequestTool);
            tools.Add(CancelChangeRequestTool);
        }

        return tools;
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

    private static JsonElement ToJsonElement(JsonNode node) =>
        JsonSerializer.SerializeToElement(node);
}
