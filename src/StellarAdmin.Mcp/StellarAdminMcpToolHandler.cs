using System.Security.Claims;
using System.Text.Json;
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

        return new ListToolsResult
        {
            Tools = McpToolSchemas.BuildTools(
                resourceSlugs,
                createSlugs,
                updateSlugs,
                deleteSlugs,
                authorized.Any(a => a.Adapter.HasApprovals)
            ),
        };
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

        var scope = McpToolArgumentParser.GetString(arguments, "scope");
        var search = McpToolArgumentParser.GetString(arguments, "search");
        var page = McpToolArgumentParser.GetInt(arguments, "page");
        var pageSize = McpToolArgumentParser.GetInt(arguments, "pageSize");
        var fields = McpToolArgumentParser.GetStringArray(arguments, "fields");
        var sort = McpToolArgumentParser.ParseSort(arguments);

        var filtersOutcome = McpToolArgumentParser.ParseFilters(arguments);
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

        var key = McpToolArgumentParser.GetString(arguments, "key");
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

        var reason = McpToolArgumentParser.GetString(arguments, "reason");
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

        var key = McpToolArgumentParser.GetString(arguments, "key");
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

        var reason = McpToolArgumentParser.GetString(arguments, "reason");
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

        var key = McpToolArgumentParser.GetString(arguments, "key");
        if (string.IsNullOrWhiteSpace(key))
        {
            return ErrorResult(
                "missing_key",
                "The 'key' argument is required for delete_record.",
                "Pass the record's 'key' string from list_records or get_record."
            );
        }

        var reason = McpToolArgumentParser.GetString(arguments, "reason");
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
        var id = McpToolArgumentParser.GetString(arguments, "id");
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
        var id = McpToolArgumentParser.GetString(arguments, "id");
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
        var resource = McpToolArgumentParser.GetString(arguments, "resource");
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
}
