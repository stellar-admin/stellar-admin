using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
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

    internal static async ValueTask<ListToolsResult> ListToolsAsync(
        RequestContext<ListToolsRequestParams> context,
        CancellationToken cancellationToken
    )
    {
        var services = context.Services;
        var authorized = await GetAuthorizedAdaptersAsync(services, cancellationToken);
        var resourceSlugs = authorized
            .Select(a => a.Adapter.Slug)
            .OrderBy(s => s, StringComparer.Ordinal)
            .ToArray();
        var createSlugs = authorized
            .Where(a => a.Capabilities.Create)
            .Select(a => a.Adapter.Slug)
            .OrderBy(s => s, StringComparer.Ordinal)
            .ToArray();
        var updateSlugs = authorized
            .Where(a => a.Capabilities.Update)
            .Select(a => a.Adapter.Slug)
            .OrderBy(s => s, StringComparer.Ordinal)
            .ToArray();
        var deleteSlugs = authorized
            .Where(a => a.Capabilities.Delete)
            .Select(a => a.Adapter.Slug)
            .OrderBy(s => s, StringComparer.Ordinal)
            .ToArray();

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

        if (authorized.Any(a => a.Adapter.HasApprovals))
        {
            tools.Add(GetChangeRequestTool);
            tools.Add(CancelChangeRequestTool);
        }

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
        var clientName = ResolveClientName(context);

        return toolName switch
        {
            "list_resources" => HandleListResources(
                await GetAuthorizedAdaptersAsync(services, cancellationToken)
            ),
            "describe_resource" => await HandleDescribeResourceAsync(
                services,
                arguments,
                cancellationToken
            ),
            "list_records" => await HandleListRecordsAsync(
                services,
                arguments,
                cancellationToken
            ),
            "get_record" => await HandleGetRecordAsync(services, arguments, cancellationToken),
            "create_record" => await HandleCreateRecordAsync(
                services,
                arguments,
                clientName,
                cancellationToken
            ),
            "update_record" => await HandleUpdateRecordAsync(
                services,
                arguments,
                clientName,
                cancellationToken
            ),
            "delete_record" => await HandleDeleteRecordAsync(
                services,
                arguments,
                clientName,
                cancellationToken
            ),
            "get_change_request" => await HandleGetChangeRequestAsync(
                services,
                arguments,
                cancellationToken
            ),
            "cancel_change_request" => await HandleCancelChangeRequestAsync(
                services,
                arguments,
                cancellationToken
            ),
            _ => ErrorResult(
                "unknown_tool",
                $"Unknown tool '{toolName}'.",
                BuildAvailableToolsHint(
                    await GetAuthorizedAdaptersAsync(services, cancellationToken)
                )
            ),
        };
    }

    private static string BuildAvailableToolsHint(IReadOnlyList<AuthorizedAdapter> authorized)
    {
        var names = new List<string>
        {
            "list_resources",
            "describe_resource",
            "list_records",
            "get_record",
        };
        if (authorized.Any(a => a.Capabilities.Create))
        {
            names.Add("create_record");
        }

        if (authorized.Any(a => a.Capabilities.Update))
        {
            names.Add("update_record");
        }

        if (authorized.Any(a => a.Capabilities.Delete))
        {
            names.Add("delete_record");
        }

        if (authorized.Any(a => a.Adapter.HasApprovals))
        {
            names.Add("get_change_request");
            names.Add("cancel_change_request");
        }

        return $"Available tools: {string.Join(", ", names)}.";
    }

    private static CallToolResult HandleListResources(IReadOnlyList<AuthorizedAdapter> authorized)
    {
        var summaries = authorized
            .OrderBy(a => a.Adapter.Slug, StringComparer.Ordinal)
            .Select(a => new McpResourceSummary(
                a.Adapter.Slug,
                a.Adapter.SingularLabel,
                a.Adapter.PluralLabel,
                a.Adapter.Description,
                a.Capabilities
            ))
            .ToArray();

        return SuccessResult(new { resources = summaries });
    }

    private static async Task<CallToolResult> HandleDescribeResourceAsync(
        IServiceProvider? services,
        IDictionary<string, JsonElement>? arguments,
        CancellationToken cancellationToken
    )
    {
        var adapterOutcome = await ResolveAuthorizedAdapterAsync(
            services,
            arguments,
            cancellationToken
        );
        if (!adapterOutcome.IsSuccess)
        {
            return ErrorResult(adapterOutcome.Error!);
        }

        var adapter = adapterOutcome.Value!;
        var (user, authorizationService) = GetAuthContext(services);
        var capabilities = await adapter.GetCapabilitiesAsync(
            user,
            authorizationService,
            cancellationToken
        );
        return SuccessResult(adapter.Describe(capabilities));
    }

    private static async Task<CallToolResult> HandleListRecordsAsync(
        IServiceProvider? services,
        IDictionary<string, JsonElement>? arguments,
        CancellationToken cancellationToken
    )
    {
        var adapterOutcome = await ResolveAuthorizedAdapterAsync(
            services,
            arguments,
            cancellationToken
        );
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
        IServiceProvider? services,
        IDictionary<string, JsonElement>? arguments,
        CancellationToken cancellationToken
    )
    {
        var adapterOutcome = await ResolveAuthorizedAdapterAsync(
            services,
            arguments,
            cancellationToken
        );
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

    private static async Task<CallToolResult> HandleCreateRecordAsync(
        IServiceProvider? services,
        IDictionary<string, JsonElement>? arguments,
        string? clientName,
        CancellationToken cancellationToken
    )
    {
        var adapterOutcome = await ResolveAuthorizedAdapterAsync(
            services,
            arguments,
            cancellationToken
        );
        if (!adapterOutcome.IsSuccess)
        {
            return ErrorResult(adapterOutcome.Error!);
        }

        var adapter = adapterOutcome.Value!;
        if (
            !await AuthorizeOperationAsync(
                adapter,
                McpMutationOperation.Create,
                services,
                cancellationToken
            )
        )
        {
            var authorized = await GetAuthorizedAdaptersAsync(services, cancellationToken);
            var creatable = authorized
                .Where(a => a.Capabilities.Create)
                .Select(a => a.Adapter.Slug)
                .OrderBy(s => s, StringComparer.Ordinal)
                .ToArray();
            var hint =
                creatable.Length > 0
                    ? $"Resources that allow create_record: {string.Join(", ", creatable)}."
                    : "No resources allow create_record for the current user.";
            return ErrorResult(
                "operation_not_allowed",
                $"Creating '{adapter.Slug}' records is not allowed through MCP.",
                hint
            );
        }

        if (arguments is null || !arguments.TryGetValue("values", out var values))
        {
            return ErrorResult(
                "missing_values",
                "The 'values' argument is required for create_record.",
                $"Call describe_resource for '{adapter.Slug}' to inspect create.fields."
            );
        }

        var reason = GetString(arguments, "reason");
        var user = GetCurrentUser(services);
        var reviewBaseUrl = ResolveReviewBaseUrl(services);

        var outcome = await adapter.CreateAsync(
            values,
            reason,
            user,
            clientName,
            reviewBaseUrl,
            cancellationToken
        );
        return outcome.IsSuccess ? SuccessResult(outcome.Value!) : ErrorResult(outcome.Error!);
    }

    private static async Task<CallToolResult> HandleUpdateRecordAsync(
        IServiceProvider? services,
        IDictionary<string, JsonElement>? arguments,
        string? clientName,
        CancellationToken cancellationToken
    )
    {
        var adapterOutcome = await ResolveAuthorizedAdapterAsync(
            services,
            arguments,
            cancellationToken
        );
        if (!adapterOutcome.IsSuccess)
        {
            return ErrorResult(adapterOutcome.Error!);
        }

        var adapter = adapterOutcome.Value!;
        if (
            !await AuthorizeOperationAsync(
                adapter,
                McpMutationOperation.Update,
                services,
                cancellationToken
            )
        )
        {
            var authorized = await GetAuthorizedAdaptersAsync(services, cancellationToken);
            var updatable = authorized
                .Where(a => a.Capabilities.Update)
                .Select(a => a.Adapter.Slug)
                .OrderBy(s => s, StringComparer.Ordinal)
                .ToArray();
            var hint =
                updatable.Length > 0
                    ? $"Resources that allow update_record: {string.Join(", ", updatable)}."
                    : "No resources allow update_record for the current user.";
            return ErrorResult(
                "operation_not_allowed",
                $"Updating '{adapter.Slug}' records is not allowed through MCP.",
                hint
            );
        }

        var key = GetString(arguments, "key");
        if (string.IsNullOrWhiteSpace(key))
        {
            return ErrorResult(
                "missing_key",
                "The 'key' argument is required for update_record.",
                "Pass the record's 'key' string from list_records or get_record."
            );
        }

        if (arguments is null || !arguments.TryGetValue("values", out var values))
        {
            return ErrorResult(
                "missing_values",
                "The 'values' argument is required for update_record.",
                $"Call describe_resource for '{adapter.Slug}' to inspect update.fields."
            );
        }

        var reason = GetString(arguments, "reason");
        var user = GetCurrentUser(services);
        var reviewBaseUrl = ResolveReviewBaseUrl(services);

        var outcome = await adapter.UpdateAsync(
            key,
            values,
            reason,
            user,
            clientName,
            reviewBaseUrl,
            cancellationToken
        );
        return outcome.IsSuccess ? SuccessResult(outcome.Value!) : ErrorResult(outcome.Error!);
    }

    private static async Task<CallToolResult> HandleDeleteRecordAsync(
        IServiceProvider? services,
        IDictionary<string, JsonElement>? arguments,
        string? clientName,
        CancellationToken cancellationToken
    )
    {
        var adapterOutcome = await ResolveAuthorizedAdapterAsync(
            services,
            arguments,
            cancellationToken
        );
        if (!adapterOutcome.IsSuccess)
        {
            return ErrorResult(adapterOutcome.Error!);
        }

        var adapter = adapterOutcome.Value!;
        if (
            !await AuthorizeOperationAsync(
                adapter,
                McpMutationOperation.Delete,
                services,
                cancellationToken
            )
        )
        {
            var authorized = await GetAuthorizedAdaptersAsync(services, cancellationToken);
            var deletable = authorized
                .Where(a => a.Capabilities.Delete)
                .Select(a => a.Adapter.Slug)
                .OrderBy(s => s, StringComparer.Ordinal)
                .ToArray();
            var hint =
                deletable.Length > 0
                    ? $"Resources that allow delete_record: {string.Join(", ", deletable)}."
                    : "No resources allow delete_record for the current user.";
            return ErrorResult(
                "operation_not_allowed",
                $"Deleting '{adapter.Slug}' records is not allowed through MCP.",
                hint
            );
        }

        var key = GetString(arguments, "key");
        if (string.IsNullOrWhiteSpace(key))
        {
            return ErrorResult(
                "missing_key",
                "The 'key' argument is required for delete_record.",
                "Pass the record's 'key' string from list_records or get_record."
            );
        }

        var reason = GetString(arguments, "reason");
        var user = GetCurrentUser(services);
        var reviewBaseUrl = ResolveReviewBaseUrl(services);

        var outcome = await adapter.DeleteAsync(
            key,
            reason,
            user,
            clientName,
            reviewBaseUrl,
            cancellationToken
        );
        return outcome.IsSuccess ? SuccessResult(outcome.Value!) : ErrorResult(outcome.Error!);
    }

    private static async Task<CallToolResult> HandleGetChangeRequestAsync(
        IServiceProvider? services,
        IDictionary<string, JsonElement>? arguments,
        CancellationToken cancellationToken
    )
    {
        var id = GetString(arguments, "id");
        if (string.IsNullOrWhiteSpace(id))
        {
            return ErrorResult(
                "missing_id",
                "The 'id' argument is required for get_change_request."
            );
        }

        var store = services?.GetService<IMcpApprovalStore>();
        if (store is null)
        {
            return ErrorResult(
                "approvals_unavailable",
                "Staged approvals are not configured on this server."
            );
        }

        var request = await store.GetAsync(id.Trim(), cancellationToken);
        if (
            request is null
            || !await IsAuthorizedForSlugAsync(services, request.Resource, cancellationToken)
        )
        {
            return ErrorResult(
                "not_found",
                $"No change request was found with id '{id}'."
            );
        }

        return SuccessResult(ToChangeRequestResult(request, ResolveReviewBaseUrl(services)));
    }

    private static async Task<CallToolResult> HandleCancelChangeRequestAsync(
        IServiceProvider? services,
        IDictionary<string, JsonElement>? arguments,
        CancellationToken cancellationToken
    )
    {
        var id = GetString(arguments, "id");
        if (string.IsNullOrWhiteSpace(id))
        {
            return ErrorResult(
                "missing_id",
                "The 'id' argument is required for cancel_change_request."
            );
        }

        var store = services?.GetService<IMcpApprovalStore>();
        if (store is null)
        {
            return ErrorResult(
                "approvals_unavailable",
                "Staged approvals are not configured on this server."
            );
        }

        var request = await store.GetAsync(id.Trim(), cancellationToken);
        if (
            request is null
            || !await IsAuthorizedForSlugAsync(services, request.Resource, cancellationToken)
        )
        {
            return ErrorResult(
                "not_found",
                $"No change request was found with id '{id}'."
            );
        }

        var effectiveStatus = request.GetEffectiveStatus(DateTimeOffset.UtcNow);
        if (effectiveStatus != McpApprovalStatus.Pending)
        {
            return ErrorResult(
                "invalid_status",
                $"Change request '{request.Id}' cannot be cancelled because its status is '{effectiveStatus.ToString().ToLowerInvariant()}'."
            );
        }

        var updated = request with
        {
            Status = McpApprovalStatus.Cancelled,
            ReviewedAt = DateTimeOffset.UtcNow,
        };
        await store.UpdateAsync(updated, cancellationToken);

        return SuccessResult(ToChangeRequestResult(updated, ResolveReviewBaseUrl(services)));
    }

    private static McpChangeRequestResult ToChangeRequestResult(
        McpChangeRequest request,
        string? reviewBaseUrl
    )
    {
        var effectiveStatus = request.GetEffectiveStatus(DateTimeOffset.UtcNow);
        var reviewUrl = string.IsNullOrWhiteSpace(reviewBaseUrl)
            ? null
            : $"{reviewBaseUrl.TrimEnd('/')}/{request.Id}";

        return new(
            request.Id,
            request.Resource,
            request.Operation.ToString().ToLowerInvariant(),
            effectiveStatus.ToString().ToLowerInvariant(),
            request.Summary,
            request.RecordKey,
            request.RecordTitle,
            request.Reason,
            request.RequestedBy,
            request.ClientName,
            request.CreatedAt,
            request.ExpiresAt,
            request.ReviewedAt,
            request.ReviewedBy,
            request.ReviewComment,
            request.AppliedRecordKey,
            reviewUrl,
            request.FieldDiffs
        );
    }

    private static ClaimsPrincipal GetCurrentUser(IServiceProvider? services) =>
        services?.GetService<IHttpContextAccessor>()?.HttpContext?.User ?? new ClaimsPrincipal();

    private static string? ResolveClientName(RequestContext<CallToolRequestParams> context)
    {
        var services = context.Services;
        var httpContext = services?.GetService<IHttpContextAccessor>()?.HttpContext;
        var resolver = services?.GetService<IOptions<StellarAdminMcpOptions>>()?.Value.ResolveClient;

        if (resolver is not null && httpContext is not null)
        {
            var resolved = resolver(httpContext);
            if (!string.IsNullOrWhiteSpace(resolved))
            {
                return resolved.Trim();
            }
        }

        var clientInfo = context.Server?.ClientInfo;
        if (clientInfo is not null && !string.IsNullOrWhiteSpace(clientInfo.Name))
        {
            return string.IsNullOrWhiteSpace(clientInfo.Version)
                ? clientInfo.Name.Trim()
                : $"{clientInfo.Name.Trim()} ({clientInfo.Version.Trim()})";
        }

        var userAgent = httpContext?.Request.Headers.UserAgent.ToString();
        return string.IsNullOrWhiteSpace(userAgent) ? null : userAgent.Trim();
    }

    private static string? ResolveReviewBaseUrl(IServiceProvider? services)
    {
        var httpContext = services?.GetService<IHttpContextAccessor>()?.HttpContext;
        if (httpContext is null)
        {
            return null;
        }

        var linkGenerator = services?.GetService<LinkGenerator>();
        var placeholderUrl = linkGenerator?.GetUriByAction(
            httpContext,
            action: "Review",
            controller: "Approvals",
            values: new { area = "StellarAdmin", id = "__ID__" }
        );

        if (!string.IsNullOrWhiteSpace(placeholderUrl))
        {
            return placeholderUrl.Replace("/__ID__", string.Empty, StringComparison.Ordinal);
        }

        var request = httpContext.Request;
        if (request.Host.HasValue)
        {
            return $"{request.Scheme}://{request.Host}{request.PathBase}/admin/approvals/review";
        }

        return null;
    }

    private static (ClaimsPrincipal User, IAuthorizationService? AuthorizationService) GetAuthContext(
        IServiceProvider? services
    )
    {
        var httpContext = services?.GetService<IHttpContextAccessor>()?.HttpContext;
        var user = httpContext?.User ?? new ClaimsPrincipal(new ClaimsIdentity());
        var authorizationService = services?.GetService<IAuthorizationService>();
        return (user, authorizationService);
    }

    private static async Task<bool> AuthorizeOperationAsync(
        IMcpResourceAdapter adapter,
        McpMutationOperation operation,
        IServiceProvider? services,
        CancellationToken cancellationToken
    )
    {
        var (user, authorizationService) = GetAuthContext(services);
        if (adapter is IMcpOperationAuthorizer operationAuthorizer)
        {
            return await operationAuthorizer.AuthorizeOperationAsync(
                operation,
                user,
                authorizationService,
                cancellationToken
            );
        }

        var capabilities = await adapter.GetCapabilitiesAsync(
            user,
            authorizationService,
            cancellationToken
        );
        return operation switch
        {
            McpMutationOperation.Create => capabilities.Create,
            McpMutationOperation.Update => capabilities.Update,
            McpMutationOperation.Delete => capabilities.Delete,
            _ => false,
        };
    }

    private static async Task<bool> IsAuthorizedForSlugAsync(
        IServiceProvider? services,
        string slug,
        CancellationToken cancellationToken
    )
    {
        if (services is null)
        {
            return false;
        }

        var registry = services.GetService<McpResourceAdapterRegistry>();
        var adapter = registry?.TryResolve(slug, services);
        if (adapter is not null)
        {
            var (user, authorizationService) = GetAuthContext(services);
            return authorizationService is null
                || await adapter.AuthorizeAsync(user, authorizationService, cancellationToken);
        }

        var authorized = await GetAuthorizedAdaptersAsync(services, cancellationToken);
        return authorized.Any(a =>
            string.Equals(a.Adapter.Slug, slug, StringComparison.OrdinalIgnoreCase)
        );
    }

    private static async Task<McpToolOutcome<IMcpResourceAdapter>> ResolveAuthorizedAdapterAsync(
        IServiceProvider? services,
        IDictionary<string, JsonElement>? arguments,
        CancellationToken cancellationToken
    )
    {
        var resource = GetString(arguments, "resource");
        if (string.IsNullOrWhiteSpace(resource))
        {
            var authorized = await GetAuthorizedAdaptersAsync(services, cancellationToken);
            var slugs = authorized
                .Select(a => a.Adapter.Slug)
                .OrderBy(s => s, StringComparer.Ordinal);
            return McpToolOutcome<IMcpResourceAdapter>.Fail(
                "missing_resource",
                "The 'resource' argument is required.",
                $"Available resources: {string.Join(", ", slugs)}."
            );
        }

        var trimmed = resource.Trim();
        if (services is not null)
        {
            var registry = services.GetService<McpResourceAdapterRegistry>();
            var adapter = registry?.TryResolve(trimmed, services);
            if (adapter is not null)
            {
                var (user, authorizationService) = GetAuthContext(services);
                if (
                    authorizationService is null
                    || await adapter.AuthorizeAsync(user, authorizationService, cancellationToken)
                )
                {
                    return McpToolOutcome<IMcpResourceAdapter>.Ok(adapter);
                }

                var authorized = await GetAuthorizedAdaptersAsync(services, cancellationToken);
                return BuildUnknownResourceOutcome(authorized, resource);
            }
        }

        var allAuthorized = await GetAuthorizedAdaptersAsync(services, cancellationToken);
        var match = allAuthorized.FirstOrDefault(a =>
            string.Equals(a.Adapter.Slug, trimmed, StringComparison.OrdinalIgnoreCase)
        );
        if (match is not null)
        {
            return McpToolOutcome<IMcpResourceAdapter>.Ok(match.Adapter);
        }

        return BuildUnknownResourceOutcome(allAuthorized, resource);
    }

    private static McpToolOutcome<IMcpResourceAdapter> BuildUnknownResourceOutcome(
        IReadOnlyList<AuthorizedAdapter> authorized,
        string resource
    )
    {
        var slugs = authorized
            .Select(a => a.Adapter.Slug)
            .OrderBy(s => s, StringComparer.Ordinal);
        return McpToolOutcome<IMcpResourceAdapter>.Fail(
            "unknown_resource",
            $"Unknown or unauthorized resource '{resource}'.",
            $"Available resources: {string.Join(", ", slugs)}."
        );
    }

    private static async Task<IReadOnlyList<AuthorizedAdapter>> GetAuthorizedAdaptersAsync(
        IServiceProvider? services,
        CancellationToken cancellationToken
    )
    {
        if (services is null)
        {
            return [];
        }

        var (user, authorizationService) = GetAuthContext(services);
        var adapters = services.GetServices<IMcpResourceAdapter>();

        var authorized = new List<AuthorizedAdapter>();
        foreach (var adapter in adapters)
        {
            if (
                authorizationService is null
                || await adapter.AuthorizeAsync(user, authorizationService, cancellationToken)
            )
            {
                var capabilities = await adapter.GetCapabilitiesAsync(
                    user,
                    authorizationService,
                    cancellationToken
                );
                authorized.Add(new(adapter, capabilities));
            }
        }

        return authorized;
    }

    private sealed record AuthorizedAdapter(
        IMcpResourceAdapter Adapter,
        McpCapabilities Capabilities
    );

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
