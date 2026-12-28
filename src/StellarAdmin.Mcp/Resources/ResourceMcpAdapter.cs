using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StellarAdmin.Resources;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Mcp;

internal sealed class ResourceMcpAdapter<TResource>(
    IServiceProvider services,
    IOptions<StellarAdminMcpOptions> mcpGlobalOptions,
    IOptions<ResourceOptions<TResource>> resourceOptions,
    IOptions<ResourceMcpOptions<TResource>> mcpOptions,
    ResourceRegistry resourceRegistry,
    ResourceValidator resourceValidator,
    IAuthorizationPolicyProvider policyProvider,
    IMcpApprovalStore approvalStore
) : IMcpResourceAdapter
    where TResource : class
{
    private readonly StellarAdminMcpOptions _mcpGlobalOptions = mcpGlobalOptions.Value;
    private readonly ResourceMcpOptions<TResource> _mcpOptions = mcpOptions.Value;
    private readonly ResourceOptions<TResource> _resourceOptions = resourceOptions.Value;

    private IReadOnlyList<ResourceResolvedWriteField>? _createFields;
    private IReadOnlyList<ResourceResolvedWriteField>? _editFields;
    private IReadOnlyList<ResolvedField>? _fields;
    private Func<TResource, string?>? _titleFormatter;

    public string? Description => _mcpOptions.Description;

    public bool HasApprovals =>
        !_mcpGlobalOptions.ReadOnly
        && (
            _mcpOptions.Create is { RequireApproval: true } or { ApprovalPredicate: not null }
            || _mcpOptions.Edit is { RequireApproval: true } or { ApprovalPredicate: not null }
            || _mcpOptions.Delete is { RequireApproval: true } or { ApprovalPredicate: not null }
        );

    public string PluralLabel => _resourceOptions.PluralLabel;

    public string SingularLabel => _resourceOptions.SingularLabel;

    public string Slug =>
        field ??=
            resourceRegistry.Find<TResource>()?.Slug ?? typeof(TResource).Name.ToLowerInvariant();

    private int DefaultPageSize =>
        Math.Min(_mcpOptions.DefaultPageSize ?? _mcpGlobalOptions.DefaultPageSize, MaxPageSize);

    private int MaxPageSize => _mcpOptions.MaxPageSize ?? _mcpGlobalOptions.MaxPageSize;

    public async Task<McpToolOutcome<McpMutationResult>> ApplyApprovedAsync(
        McpChangeRequest request,
        CancellationToken cancellationToken
    )
    {
        if (_mcpGlobalOptions.ReadOnly)
        {
            return McpToolOutcome<McpMutationResult>.Fail(
                "operation_not_allowed",
                "The MCP server is in read-only mode."
            );
        }

        switch (request.Operation)
        {
            case McpMutationOperation.Create:
            {
                if (_mcpOptions.Create is not { } createOptions)
                {
                    return McpToolOutcome<McpMutationResult>.Fail(
                        "operation_not_allowed",
                        $"Creating '{Slug}' records is not enabled through MCP."
                    );
                }

                using var doc = JsonDocument.Parse(request.PayloadJson ?? "{}");
                return await ExecuteCreateDirectAsync(
                    createOptions,
                    doc.RootElement.Clone(),
                    cancellationToken
                );
            }

            case McpMutationOperation.Update:
            {
                if (_mcpOptions.Edit is not { } editOptions)
                {
                    return McpToolOutcome<McpMutationResult>.Fail(
                        "operation_not_allowed",
                        $"Updating '{Slug}' records is not enabled through MCP."
                    );
                }

                if (string.IsNullOrWhiteSpace(request.RecordKey))
                {
                    return McpToolOutcome<McpMutationResult>.Fail(
                        "invalid_key",
                        "The staged update request is missing a record key."
                    );
                }

                using var doc = JsonDocument.Parse(request.PayloadJson ?? "{}");
                return await ExecuteUpdateDirectAsync(
                    editOptions,
                    request.RecordKey,
                    doc.RootElement.Clone(),
                    cancellationToken
                );
            }

            case McpMutationOperation.Delete:
            {
                if (_mcpOptions.Delete is not { } deleteOptions)
                {
                    return McpToolOutcome<McpMutationResult>.Fail(
                        "operation_not_allowed",
                        $"Deleting '{Slug}' records is not enabled through MCP."
                    );
                }

                if (string.IsNullOrWhiteSpace(request.RecordKey))
                {
                    return McpToolOutcome<McpMutationResult>.Fail(
                        "invalid_key",
                        "The staged delete request is missing a record key."
                    );
                }

                return await ExecuteDeleteDirectAsync(
                    deleteOptions,
                    request.RecordKey,
                    cancellationToken
                );
            }

            default:
                return McpToolOutcome<McpMutationResult>.Fail(
                    "invalid_operation",
                    $"Unsupported mutation operation '{request.Operation}'."
                );
        }
    }

    public async Task<bool> AuthorizeAsync(
        ClaimsPrincipal user,
        IAuthorizationService authorizationService,
        CancellationToken cancellationToken
    )
    {
        var metadata = new List<object>();
        metadata.AddRange(resourceRegistry.GetAuthorizationMetadata<TResource>(services));
        metadata.AddRange(_mcpOptions.AuthorizationMetadata);

        return await AuthorizeMetadataAsync(metadata, user, authorizationService);
    }

    public async Task<McpStaleCheckResult> CheckStaleAsync(
        McpChangeRequest request,
        CancellationToken cancellationToken
    )
    {
        if (
            request.Operation == McpMutationOperation.Create
            || string.IsNullOrWhiteSpace(request.RecordKey)
        )
        {
            return new(IsStale: false, RecordMissing: false, ChangedFields: []);
        }

        var record = await FindRecordAsync(request.RecordKey, cancellationToken);
        if (record is null)
        {
            return new(IsStale: true, RecordMissing: true, ChangedFields: []);
        }

        if (request.Operation == McpMutationOperation.Update && _mcpOptions.Edit is not null)
        {
            var writeFields = GetEditFields()
                .ToDictionary(f => f.JsonName, StringComparer.OrdinalIgnoreCase);
            var changed = new List<string>();
            foreach (var (fieldName, expected) in request.OriginalFieldSnapshot)
            {
                if (!writeFields.TryGetValue(fieldName, out var field))
                {
                    continue;
                }

                var current = FormatWriteFieldValue(record, field, forDisplay: false);
                if (!string.Equals(current, expected, StringComparison.Ordinal))
                {
                    changed.Add(fieldName);
                }
            }

            return new(changed.Count > 0, false, changed);
        }

        var readFields = GetFields()
            .ToDictionary(f => f.JsonName, StringComparer.OrdinalIgnoreCase);
        var changedReadFields = new List<string>();
        foreach (var (fieldName, expected) in request.OriginalFieldSnapshot)
        {
            if (!readFields.TryGetValue(fieldName, out var field))
            {
                continue;
            }

            var current = FormatReadFieldValue(record, field, forDisplay: false);
            if (!string.Equals(current, expected, StringComparison.Ordinal))
            {
                changedReadFields.Add(fieldName);
            }
        }

        return new(changedReadFields.Count > 0, false, changedReadFields);
    }

    public async Task<McpToolOutcome<McpMutationResult>> CreateAsync(
        JsonElement values,
        string? reason,
        ClaimsPrincipal user,
        string? clientName,
        string? reviewBaseUrl,
        CancellationToken cancellationToken
    )
    {
        if (_mcpGlobalOptions.ReadOnly || _mcpOptions.Create is not { } createOptions)
        {
            return McpToolOutcome<McpMutationResult>.Fail(
                "operation_not_allowed",
                $"Creating '{Slug}' records is not enabled through MCP."
            );
        }

        if (createOptions.RequireReason && string.IsNullOrWhiteSpace(reason))
        {
            return McpToolOutcome<McpMutationResult>.Fail(
                "reason_required",
                $"Creating '{Slug}' records requires a non-empty 'reason' explaining why this change is being proposed."
            );
        }

        var writeFields = GetCreateFields();
        if (writeFields.Count == 0)
        {
            return McpToolOutcome<McpMutationResult>.Fail(
                "operation_not_configured",
                $"Creating '{Slug}' records has no writable fields configured."
            );
        }

        if (createOptions.RequireApproval || createOptions.ApprovalPredicate is not null)
        {
            var staged = await TryStageCreateAsync(
                createOptions,
                values,
                reason,
                user,
                clientName,
                reviewBaseUrl,
                cancellationToken
            );
            if (staged is not null)
            {
                return staged;
            }
        }

        return await ExecuteCreateDirectAsync(createOptions, values, cancellationToken);
    }

    public async Task<McpToolOutcome<McpMutationResult>> DeleteAsync(
        string key,
        string? reason,
        ClaimsPrincipal user,
        string? clientName,
        string? reviewBaseUrl,
        CancellationToken cancellationToken
    )
    {
        if (_mcpGlobalOptions.ReadOnly || _mcpOptions.Delete is not { } deleteOptions)
        {
            return McpToolOutcome<McpMutationResult>.Fail(
                "operation_not_allowed",
                $"Deleting '{Slug}' records is not enabled through MCP."
            );
        }

        if (deleteOptions.RequireReason && string.IsNullOrWhiteSpace(reason))
        {
            return McpToolOutcome<McpMutationResult>.Fail(
                "reason_required",
                $"Deleting '{Slug}' records requires a non-empty 'reason' explaining why this change is being proposed."
            );
        }

        if (string.IsNullOrWhiteSpace(key))
        {
            return McpToolOutcome<McpMutationResult>.Fail(
                "invalid_key",
                $"A non-empty 'key' is required to delete a record from '{Slug}'."
            );
        }

        if (deleteOptions.RequireApproval || deleteOptions.ApprovalPredicate is not null)
        {
            var staged = await TryStageDeleteAsync(
                deleteOptions,
                key,
                reason,
                user,
                clientName,
                reviewBaseUrl,
                cancellationToken
            );
            if (staged is not null)
            {
                return staged;
            }
        }

        return await ExecuteDeleteDirectAsync(deleteOptions, key, cancellationToken);
    }

    public McpResourceDescription Describe(McpCapabilities capabilities)
    {
        var fields = GetFields();
        var (effectiveScopes, effectiveDefaultScope) = GetEffectiveScopes();
        var scopes = effectiveScopes
            .Select(s => new McpScopeDescription(
                s.Key,
                s.Label,
                s.Description,
                string.Equals(s.Key, effectiveDefaultScope, StringComparison.OrdinalIgnoreCase)
            ))
            .ToArray();

        var effectiveSearch = GetEffectiveSearch();
        var search = new McpSearchDescription(
            effectiveSearch is not null,
            effectiveSearch?.Description
        );

        McpSortDescription? defaultSort = null;
        if (_mcpOptions.DefaultSort is { } configuredSort)
        {
            defaultSort = new(
                ResourceMcpValueConverter.ToCamelPath(configuredSort.PropertyPath),
                configuredSort.Direction == ResourceSortDirection.Descending ? "desc" : "asc"
            );
        }

        var fieldDescriptions = fields
            .Select(f => new McpFieldDescription(
                f.JsonName,
                f.Label,
                f.SchemaType,
                f.Format,
                f.IsNullable,
                f.Description,
                f.EnumValues,
                ReferenceResource: null,
                f.Filterable,
                f.Filterable
                    ? f.AllowedOperators.Select(ResourceMcpValueConverter.ToOperatorString).ToArray()
                    : [],
                f.Sortable
            ))
            .ToArray();

        McpWriteOperationDescription? createDescription = null;
        if (capabilities.Create && _mcpOptions.Create is { } createOpts)
        {
            createDescription = new(
                GetCreateFields()
                    .Select(f => new McpWriteFieldDescription(
                        f.JsonName,
                        f.Label,
                        f.SchemaType,
                        f.Format,
                        f.IsNullable,
                        f.IsRequired,
                        f.Description,
                        f.EnumValues,
                        ReferenceResource: null,
                        f.Constraints
                    ))
                    .ToArray(),
                createOpts.ApprovalMode,
                createOpts.RequireReason
            );
        }

        McpWriteOperationDescription? updateDescription = null;
        if (capabilities.Update && _mcpOptions.Edit is { } editOpts)
        {
            updateDescription = new(
                GetEditFields()
                    .Select(f => new McpWriteFieldDescription(
                        f.JsonName,
                        f.Label,
                        f.SchemaType,
                        f.Format,
                        f.IsNullable,
                        f.IsRequired,
                        f.Description,
                        f.EnumValues,
                        ReferenceResource: null,
                        f.Constraints
                    ))
                    .ToArray(),
                editOpts.ApprovalMode,
                editOpts.RequireReason
            );
        }

        McpDeleteOperationDescription? deleteDescription = null;
        if (capabilities.Delete && _mcpOptions.Delete is { } deleteOpts)
        {
            deleteDescription = new(deleteOpts.ApprovalMode, deleteOpts.RequireReason);
        }

        return new(
            Slug,
            SingularLabel,
            PluralLabel,
            Description,
            capabilities,
            scopes,
            search,
            defaultSort,
            DefaultPageSize,
            MaxPageSize,
            fieldDescriptions,
            createDescription,
            updateDescription,
            deleteDescription
        );
    }

    public async Task<McpToolOutcome<McpRecordResult>> GetAsync(
        string key,
        CancellationToken cancellationToken
    )
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return McpToolOutcome<McpRecordResult>.Fail(
                "invalid_key",
                $"A non-empty 'key' is required to retrieve a record from '{Slug}'."
            );
        }

        var record = await FindRecordAsync(key, cancellationToken);
        if (record is null)
        {
            return McpToolOutcome<McpRecordResult>.Fail(
                "not_found",
                $"No '{SingularLabel}' record was found with key '{key}'."
            );
        }

        var recordKey = GetKey(record) ?? key;
        var title = FormatTitle(record);
        var json = SerializeRecord(record, GetFields());

        return McpToolOutcome<McpRecordResult>.Ok(new(Slug, recordKey, title, json));
    }

    public async Task<McpCapabilities> GetCapabilitiesAsync(
        ClaimsPrincipal user,
        IAuthorizationService? authorizationService,
        CancellationToken cancellationToken
    )
    {
        if (_mcpGlobalOptions.ReadOnly)
        {
            return new(Read: true, Create: false, Update: false, Delete: false);
        }

        var canCreate =
            _mcpOptions.Create is { } create
            && await AuthorizeMetadataAsync(
                create.AuthorizationMetadata,
                user,
                authorizationService
            );

        var canUpdate =
            _mcpOptions.Edit is { } edit
            && await AuthorizeMetadataAsync(edit.AuthorizationMetadata, user, authorizationService);

        var canDelete =
            _mcpOptions.Delete is { } delete
            && await AuthorizeMetadataAsync(
                delete.AuthorizationMetadata,
                user,
                authorizationService
            );

        return new(Read: true, Create: canCreate, Update: canUpdate, Delete: canDelete);
    }

    public async Task<McpToolOutcome<McpListResult>> ListAsync(
        McpListRequest request,
        CancellationToken cancellationToken
    )
    {
        var fields = GetFields();
        var fieldsByName = fields.ToDictionary(f => f.JsonName, StringComparer.OrdinalIgnoreCase);

        IReadOnlyList<ResolvedField> projectedFields = fields;
        if (request.Fields is { Count: > 0 })
        {
            var selected = new List<ResolvedField>();
            var unknown = new List<string>();
            foreach (var name in request.Fields)
            {
                if (fieldsByName.TryGetValue(name, out var matched))
                {
                    if (!selected.Contains(matched))
                    {
                        selected.Add(matched);
                    }
                }
                else
                {
                    unknown.Add(name);
                }
            }

            if (unknown.Count > 0)
            {
                return McpToolOutcome<McpListResult>.Fail(
                    "invalid_field",
                    $"Unknown field(s) on '{Slug}': {string.Join(", ", unknown)}.",
                    $"Available fields: {string.Join(", ", fields.Select(f => f.JsonName))}."
                );
            }

            projectedFields = selected;
        }

        var (effectiveScopes, effectiveDefaultScope) = GetEffectiveScopes();
        string? appliedScope = null;
        if (effectiveScopes.Count > 0)
        {
            var requestedScopeKey = string.IsNullOrWhiteSpace(request.Scope)
                ? effectiveDefaultScope
                : request.Scope.Trim();

            if (!string.IsNullOrWhiteSpace(requestedScopeKey))
            {
                var scope = effectiveScopes.FirstOrDefault(s =>
                    string.Equals(s.Key, requestedScopeKey, StringComparison.OrdinalIgnoreCase)
                );
                if (scope is null)
                {
                    return McpToolOutcome<McpListResult>.Fail(
                        "invalid_scope",
                        $"Unknown scope '{request.Scope}' for resource '{Slug}'.",
                        $"Valid scopes: {string.Join(", ", effectiveScopes.Select(s => s.Key))}."
                    );
                }

                appliedScope = scope.Key;
            }
        }
        else if (!string.IsNullOrWhiteSpace(request.Scope))
        {
            return McpToolOutcome<McpListResult>.Fail(
                "invalid_scope",
                $"Resource '{Slug}' does not define any scopes."
            );
        }

        string? appliedSearch = null;
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            if (GetEffectiveSearch() is null)
            {
                return McpToolOutcome<McpListResult>.Fail(
                    "search_not_supported",
                    $"Resource '{Slug}' does not support text search."
                );
            }

            appliedSearch = request.Search.Trim();
        }

        var translatedFilters = new List<ResourceFilter>();
        if (request.Filters is { Count: > 0 })
        {
            foreach (var criterion in request.Filters)
            {
                if (!fieldsByName.TryGetValue(criterion.Field, out var field))
                {
                    return McpToolOutcome<McpListResult>.Fail(
                        "invalid_filter_field",
                        $"Unknown filter field '{criterion.Field}' on '{Slug}'.",
                        $"Filterable fields: {string.Join(", ", fields.Where(f => f.Filterable).Select(f => f.JsonName))}."
                    );
                }

                if (!field.Filterable)
                {
                    var filterableNames = fields
                        .Where(f => f.Filterable)
                        .Select(f => f.JsonName)
                        .ToArray();
                    return McpToolOutcome<McpListResult>.Fail(
                        "field_not_filterable",
                        $"Field '{field.JsonName}' on '{Slug}' is not filterable.",
                        filterableNames.Length > 0
                            ? $"Filterable fields: {string.Join(", ", filterableNames)}."
                            : $"No fields on '{Slug}' are filterable."
                    );
                }

                var filterOutcome = TranslateFilter(field, criterion);
                if (!filterOutcome.IsSuccess)
                {
                    return new(null, filterOutcome.Error);
                }

                translatedFilters.Add(filterOutcome.Value!);
            }
        }

        ResourceSort? appliedSort = null;
        if (request.Sort is { } sortRequest && !string.IsNullOrWhiteSpace(sortRequest.Field))
        {
            if (!fieldsByName.TryGetValue(sortRequest.Field, out var sortField))
            {
                return McpToolOutcome<McpListResult>.Fail(
                    "invalid_sort_field",
                    $"Unknown sort field '{sortRequest.Field}' on '{Slug}'.",
                    $"Sortable fields: {string.Join(", ", fields.Where(f => f.Sortable).Select(f => f.JsonName))}."
                );
            }

            if (!sortField.Sortable)
            {
                var sortableNames = fields
                    .Where(f => f.Sortable)
                    .Select(f => f.JsonName)
                    .ToArray();
                return McpToolOutcome<McpListResult>.Fail(
                    "field_not_sortable",
                    $"Field '{sortField.JsonName}' on '{Slug}' is not sortable.",
                    sortableNames.Length > 0
                        ? $"Sortable fields: {string.Join(", ", sortableNames)}."
                        : $"No fields on '{Slug}' are sortable."
                );
            }

            var directionText = sortRequest.Direction?.Trim().ToLowerInvariant();
            if (directionText is not (null or "" or "asc" or "desc"))
            {
                return McpToolOutcome<McpListResult>.Fail(
                    "invalid_sort_direction",
                    $"Sort direction '{sortRequest.Direction}' is invalid.",
                    "Use 'asc' or 'desc'."
                );
            }

            var direction =
                directionText == "desc"
                    ? ResourceSortDirection.Descending
                    : ResourceSortDirection.Ascending;

            appliedSort = new(sortField.PropertyPath, direction)
            {
                Selector = sortField.BuildSelector(),
            };
        }
        else if (_mcpOptions.DefaultSort is { } defaultSort)
        {
            appliedSort = new(defaultSort.PropertyPath, defaultSort.Direction)
            {
                Selector = defaultSort.Selector,
            };
        }

        var page = Math.Max(1, request.Page ?? 1);
        var pageSize = Math.Clamp(request.PageSize ?? DefaultPageSize, 1, MaxPageSize);

        var dataSource = services.GetRequiredService<IResourceDataSource<TResource>>();
        var listRequest = new ResourceListRequest
        {
            Fields = projectedFields.Select(f => f.BuildSelector()).ToArray(),
            Filters = translatedFilters,
            Paging = new(page, pageSize),
            Scope = appliedScope,
            Search = appliedSearch,
            Sort = appliedSort,
        };

        var result = await dataSource.ListAsync(listRequest, cancellationToken);
        var records = result.Items.Select(r => SerializeRecord(r, projectedFields)).ToArray();
        var hasMore = (long)page * pageSize < result.TotalCount;

        return McpToolOutcome<McpListResult>.Ok(
            new(Slug, appliedScope, page, pageSize, result.TotalCount, hasMore, records)
        );
    }

    public async Task<McpToolOutcome<McpMutationResult>> UpdateAsync(
        string key,
        JsonElement values,
        string? reason,
        ClaimsPrincipal user,
        string? clientName,
        string? reviewBaseUrl,
        CancellationToken cancellationToken
    )
    {
        if (_mcpGlobalOptions.ReadOnly || _mcpOptions.Edit is not { } editOptions)
        {
            return McpToolOutcome<McpMutationResult>.Fail(
                "operation_not_allowed",
                $"Updating '{Slug}' records is not enabled through MCP."
            );
        }

        if (editOptions.RequireReason && string.IsNullOrWhiteSpace(reason))
        {
            return McpToolOutcome<McpMutationResult>.Fail(
                "reason_required",
                $"Updating '{Slug}' records requires a non-empty 'reason' explaining why this change is being proposed."
            );
        }

        if (string.IsNullOrWhiteSpace(key))
        {
            return McpToolOutcome<McpMutationResult>.Fail(
                "invalid_key",
                $"A non-empty 'key' is required to update a record on '{Slug}'."
            );
        }

        var writeFields = GetEditFields();
        if (writeFields.Count == 0)
        {
            return McpToolOutcome<McpMutationResult>.Fail(
                "operation_not_configured",
                $"Updating '{Slug}' records has no writable fields configured."
            );
        }

        if (editOptions.RequireApproval || editOptions.ApprovalPredicate is not null)
        {
            var staged = await TryStageUpdateAsync(
                editOptions,
                key,
                values,
                reason,
                user,
                clientName,
                reviewBaseUrl,
                cancellationToken
            );
            if (staged is not null)
            {
                return staged;
            }
        }

        return await ExecuteUpdateDirectAsync(editOptions, key, values, cancellationToken);
    }

    private async Task<bool> AuthorizeMetadataAsync(
        IReadOnlyList<object> metadata,
        ClaimsPrincipal user,
        IAuthorizationService? authorizationService
    )
    {
        if (authorizationService is null)
        {
            return true;
        }

        var authorizeData = metadata.OfType<IAuthorizeData>().ToArray();
        if (authorizeData.Length == 0)
        {
            return true;
        }

        var policy = await AuthorizationPolicy.CombineAsync(policyProvider, authorizeData);
        if (policy is null)
        {
            return true;
        }

        var result = await authorizationService.AuthorizeAsync(user, resource: null, policy);
        return result.Succeeded;
    }

    private McpToolOutcome<McpMutationResult> BuildPendingOutcome(
        McpChangeRequest changeRequest,
        string? reviewBaseUrl
    )
    {
        var reviewUrl = string.IsNullOrWhiteSpace(reviewBaseUrl)
            ? null
            : $"{reviewBaseUrl.TrimEnd('/')}/{changeRequest.Id}";

        return McpToolOutcome<McpMutationResult>.Ok(
            new(
                Slug,
                "pending_approval",
                Key: changeRequest.RecordKey,
                Title: changeRequest.RecordTitle,
                Record: null,
                ChangeRequestId: changeRequest.Id,
                ReviewUrl: reviewUrl,
                Summary: changeRequest.Summary,
                ExpiresAt: changeRequest.ExpiresAt
            )
        );
    }

    private static McpError BuildValidationError(IReadOnlyList<ResourceValidationError> errors) =>
        BuildValidationError(
            errors
                .Select(e => new McpValidationError(
                    string.IsNullOrWhiteSpace(e.FieldName)
                        ? null
                        : ResourceMcpValueConverter.ToCamelPath(e.FieldName),
                    e.Message
                ))
                .ToArray()
        );

    private static McpError BuildValidationError(IReadOnlyList<McpValidationError> errors) =>
        new(
            "validation_failed",
            "One or more validation errors occurred.",
            "Fix the invalid field values reported in 'validationErrors' and retry.",
            errors
        );

    private McpChangeRequest CreatePendingChangeRequest(
        McpMutationOperation operation,
        string? recordKey,
        string? recordTitle,
        string summary,
        string? reason,
        ClaimsPrincipal user,
        string? clientName,
        string? payloadJson,
        IReadOnlyList<McpFieldDiff> diffs,
        IReadOnlyDictionary<string, string?> originalSnapshot,
        TimeSpan? operationExpiration
    )
    {
        var now = DateTimeOffset.UtcNow;
        var expiration = operationExpiration ?? _mcpGlobalOptions.DefaultApprovalExpiration;
        var id = $"cr_{Guid.NewGuid():N}"[..15];
        var requestedBy =
            user.Identity?.IsAuthenticated == true && !string.IsNullOrWhiteSpace(user.Identity.Name)
                ? user.Identity.Name
                : "MCP Agent";

        return new()
        {
            Id = id,
            Resource = Slug,
            ResourceSingularLabel = SingularLabel,
            Operation = operation,
            RecordKey = recordKey,
            RecordTitle = recordTitle,
            Summary = summary,
            Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
            RequestedBy = requestedBy,
            ClientName = string.IsNullOrWhiteSpace(clientName) ? null : clientName.Trim(),
            PayloadJson = payloadJson,
            FieldDiffs = diffs,
            OriginalFieldSnapshot = originalSnapshot,
            Status = McpApprovalStatus.Pending,
            CreatedAt = now,
            ExpiresAt = now + expiration,
        };
    }

    private ResolvedField CreateField(PropertyInfo[] properties, Action<McpFieldOptions>? configure)
    {
        var opts = new McpFieldOptions();
        configure?.Invoke(opts);

        var leaf = properties[^1];
        var clrType = leaf.PropertyType;
        var underlying = Nullable.GetUnderlyingType(clrType) ?? clrType;
        var isNullable = IsPropertyNullable(leaf);
        var (schemaType, enumValues) = ResourceMcpValueConverter.GetSchemaType(underlying);
        var path = ResourcePropertyPath.GetName(properties);

        var allowedOperators = opts.AllowedOperators is { Count: > 0 } configuredOps
            ? configuredOps.Distinct().ToArray()
            : ResourceMcpValueConverter.GetDefaultOperators(clrType, isNullable);

        return new(
            PropertyPath: path,
            JsonName: ResourceMcpValueConverter.ToCamelPath(path),
            Label: McpPropertyMetadata.GetLabel(leaf),
            Properties: properties,
            ClrType: clrType,
            SchemaType: schemaType,
            Format: McpPropertyMetadata.GetFormat(leaf),
            IsNullable: isNullable,
            Description: opts.Description ?? McpPropertyMetadata.GetDescription(leaf),
            EnumValues: enumValues,
            Filterable: opts.Filterable ?? false,
            AllowedOperators: allowedOperators,
            Sortable: opts.Sortable ?? false
        );
    }

    private static ResourceResolvedWriteField CreateWriteField(
        PropertyInfo[] properties,
        bool isCreate,
        Action<McpWriteFieldOptions>? configure
    )
    {
        var opts = new McpWriteFieldOptions();
        configure?.Invoke(opts);

        var leaf = properties[^1];
        var clrType = leaf.PropertyType;
        var underlying = Nullable.GetUnderlyingType(clrType) ?? clrType;
        var isNullable = IsPropertyNullable(leaf);
        var (schemaType, enumValues) = ResourceMcpValueConverter.GetSchemaType(underlying);
        var path = ResourcePropertyPath.GetName(properties);
        var hasRequired = leaf.GetCustomAttribute<RequiredAttribute>() is not null;

        var isRequired = isCreate
            ? opts.Required ?? (hasRequired || (!isNullable && underlying != typeof(bool)))
            : opts.Required ?? false;

        return new(
            PropertyPath: path,
            JsonName: ResourceMcpValueConverter.ToCamelPath(path),
            Label: McpPropertyMetadata.GetLabel(leaf),
            Properties: properties,
            ClrType: clrType,
            SchemaType: schemaType,
            Format: McpPropertyMetadata.GetFormat(leaf),
            IsNullable: isNullable,
            IsRequired: isRequired,
            Description: opts.Description ?? McpPropertyMetadata.GetDescription(leaf),
            EnumValues: enumValues,
            Constraints: McpPropertyMetadata.GetConstraints(leaf)
        );
    }

    private async Task<McpToolOutcome<McpMutationResult>> ExecuteCreateDirectAsync(
        ResourceMcpCreateOptions<TResource> createOptions,
        JsonElement values,
        CancellationToken cancellationToken
    )
    {
        var handler = ResolveCreateHandler(createOptions);
        if (handler is null)
        {
            return McpToolOutcome<McpMutationResult>.Fail(
                "handler_not_configured",
                $"No create handler is configured for '{Slug}'. Implement IResourceCreateHandler<{typeof(TResource).Name}> on the data source or pass a handler type to AllowCreate<THandler>()."
            );
        }

        var writeFields = GetCreateFields();
        var record = Activator.CreateInstance<TResource>();

        var bindError = ResourceMcpWriteBinder.ApplyValues(record, Slug, values, writeFields);
        if (bindError is not null)
        {
            return new(null, bindError);
        }

        var validationError = await ValidateRecordAsync(
            record,
            writeFields,
            ResourceValidationOperation.Create,
            cancellationToken
        );
        if (validationError is not null)
        {
            return new(null, validationError);
        }

        var operationResult = await handler.CreateAsync(record, cancellationToken);
        if (!operationResult.IsSuccess)
        {
            return operationResult.IsNotFound
                ? McpToolOutcome<McpMutationResult>.Fail(
                    "not_found",
                    $"The '{SingularLabel}' record could not be created."
                )
                : new(null, BuildValidationError(operationResult.Errors));
        }

        var createdKey = operationResult.Key ?? GetKey(record);
        if (!string.IsNullOrWhiteSpace(createdKey))
        {
            var fetched = await GetAsync(createdKey, cancellationToken);
            if (fetched.IsSuccess)
            {
                return McpToolOutcome<McpMutationResult>.Ok(
                    new(
                        Slug,
                        "created",
                        fetched.Value!.Key,
                        fetched.Value.Title,
                        fetched.Value.Record
                    )
                );
            }
        }

        return McpToolOutcome<McpMutationResult>.Ok(
            new(
                Slug,
                "created",
                createdKey,
                FormatTitle(record),
                SerializeRecord(record, GetFields())
            )
        );
    }

    private async Task<McpToolOutcome<McpMutationResult>> ExecuteDeleteDirectAsync(
        ResourceMcpDeleteOptions<TResource> deleteOptions,
        string key,
        CancellationToken cancellationToken
    )
    {
        var handler = ResolveDeleteHandler(deleteOptions);
        if (handler is null)
        {
            return McpToolOutcome<McpMutationResult>.Fail(
                "handler_not_configured",
                $"No delete handler is configured for '{Slug}'. Implement IResourceDeleteHandler<{typeof(TResource).Name}> on the data source or pass a handler type to AllowDelete<THandler>()."
            );
        }

        var operationResult = await handler.DeleteAsync(key, cancellationToken);
        if (operationResult.IsNotFound)
        {
            return McpToolOutcome<McpMutationResult>.Fail(
                "not_found",
                $"No '{SingularLabel}' record was found with key '{key}'."
            );
        }

        if (!operationResult.IsSuccess)
        {
            return new(null, BuildValidationError(operationResult.Errors));
        }

        return McpToolOutcome<McpMutationResult>.Ok(new(Slug, "deleted", Key: key));
    }

    private async Task<McpToolOutcome<McpMutationResult>> ExecuteUpdateDirectAsync(
        ResourceMcpEditOptions<TResource> editOptions,
        string key,
        JsonElement values,
        CancellationToken cancellationToken
    )
    {
        var handler = ResolveEditHandler(editOptions);
        if (handler is null)
        {
            return McpToolOutcome<McpMutationResult>.Fail(
                "handler_not_configured",
                $"No edit handler is configured for '{Slug}'. Implement IResourceEditHandler<{typeof(TResource).Name}> on the data source or pass a handler type to AllowEdit<THandler>()."
            );
        }

        var writeFields = GetEditFields();
        var record = await handler.FindAsync(key, cancellationToken);
        if (record is null)
        {
            return McpToolOutcome<McpMutationResult>.Fail(
                "not_found",
                $"No '{SingularLabel}' record was found with key '{key}'."
            );
        }

        var bindError = ResourceMcpWriteBinder.ApplyValues(record, Slug, values, writeFields);
        if (bindError is not null)
        {
            return new(null, bindError);
        }

        var validationError = await ValidateRecordAsync(
            record,
            writeFields,
            ResourceValidationOperation.Edit,
            cancellationToken
        );
        if (validationError is not null)
        {
            return new(null, validationError);
        }

        var operationResult = await handler.UpdateAsync(key, record, cancellationToken);
        if (operationResult.IsNotFound)
        {
            return McpToolOutcome<McpMutationResult>.Fail(
                "not_found",
                $"No '{SingularLabel}' record was found with key '{key}'."
            );
        }

        if (!operationResult.IsSuccess)
        {
            return new(null, BuildValidationError(operationResult.Errors));
        }

        var savedKey = operationResult.Key ?? GetKey(record) ?? key;
        var fetched = await GetAsync(savedKey, cancellationToken);
        if (fetched.IsSuccess)
        {
            return McpToolOutcome<McpMutationResult>.Ok(
                new(Slug, "updated", fetched.Value!.Key, fetched.Value.Title, fetched.Value.Record)
            );
        }

        return McpToolOutcome<McpMutationResult>.Ok(
            new(
                Slug,
                "updated",
                savedKey,
                FormatTitle(record),
                SerializeRecord(record, GetFields())
            )
        );
    }

    private async Task<TResource?> FindRecordAsync(string key, CancellationToken cancellationToken)
    {
        if (_mcpOptions.ViewHandlerType is { } viewHandlerType)
        {
            var viewHandler = (IResourceViewHandler<TResource>)
                services.GetRequiredService(viewHandlerType);
            return await viewHandler.FindAsync(key, cancellationToken);
        }

        var dataSource = services.GetRequiredService<IResourceDataSource<TResource>>();
        if (dataSource is IResourceViewHandler<TResource> directViewHandler)
        {
            return await directViewHandler.FindAsync(key, cancellationToken);
        }

        var result = await dataSource.ListAsync(
            new ResourceListRequest { Keys = [key] },
            cancellationToken
        );

        foreach (var item in result.Items)
        {
            if (string.Equals(GetKey(item), key, StringComparison.Ordinal))
            {
                return item;
            }
        }

        return null;
    }

    private static string? FormatReadFieldValue(
        TResource resource,
        ResolvedField field,
        bool forDisplay
    )
    {
        var value = ResourcePropertyPath.GetValue(resource, field.Properties);
        var leaf = field.Properties[^1];
        if (value is null)
        {
            return forDisplay ? McpPropertyMetadata.FormatDisplayValue(null, leaf) : null;
        }

        return forDisplay
            ? McpPropertyMetadata.FormatDisplayValue(value, leaf)
            : McpPropertyMetadata.FormatCanonicalScalar(value);
    }

    private string? FormatTitle(TResource resource)
    {
        if (_titleFormatter is null && _resourceOptions.Title is { } expr)
        {
            _titleFormatter = expr.Compile();
        }

        return _titleFormatter?.Invoke(resource);
    }

    private static string? FormatWriteFieldValue(
        TResource resource,
        ResourceResolvedWriteField field,
        bool forDisplay
    )
    {
        var value = ResourcePropertyPath.GetValue(resource, field.Properties);
        var leaf = field.Properties[^1];
        if (value is null)
        {
            return forDisplay ? McpPropertyMetadata.FormatDisplayValue(null, leaf) : null;
        }

        return forDisplay
            ? McpPropertyMetadata.FormatDisplayValue(value, leaf)
            : McpPropertyMetadata.FormatCanonicalScalar(value);
    }

    private IReadOnlyList<ResourceResolvedWriteField> GetCreateFields() =>
        _createFields ??= ResolveWriteFields(_mcpOptions.Create!.Fields, isCreate: true);

    private IReadOnlyList<ResourceResolvedWriteField> GetEditFields() =>
        _editFields ??= ResolveWriteFields(_mcpOptions.Edit!.Fields, isCreate: false);

    private (IReadOnlyList<ResourceMcpScope> Scopes, string? DefaultScope) GetEffectiveScopes()
    {
        if (_mcpOptions.ScopesDisabled)
        {
            return ([], null);
        }

        if (_mcpOptions.HasScopesOverride)
        {
            return (_mcpOptions.Scopes, _mcpOptions.DefaultScope);
        }

        if (_resourceOptions.Scopes is { } resourceScopes)
        {
            var scopes = resourceScopes
                .Items.Select(scope => new ResourceMcpScope(
                    scope.Id,
                    scope.Title,
                    scope.Description
                ))
                .ToArray();
            return (scopes, resourceScopes.DefaultScope);
        }

        return ([], null);
    }

    private ResourceMcpSearch? GetEffectiveSearch()
    {
        if (_mcpOptions.SearchDisabled)
        {
            return null;
        }

        if (_mcpOptions.Search is { } mcpSearch)
        {
            return mcpSearch;
        }

        if (_resourceOptions.Search is { } resourceSearch)
        {
            return new(resourceSearch.Description);
        }

        return null;
    }

    private IReadOnlyList<ResolvedField> GetFields()
    {
        if (_fields is not null)
        {
            return _fields;
        }

        var result = new List<ResolvedField>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var includeAll = _mcpOptions.IncludeAllScalarFields || _mcpOptions.ExplicitFields.Count == 0;
        if (includeAll)
        {
            foreach (var property in GetPublicReadableScalarProperties())
            {
                if (
                    _mcpOptions.ExcludedPaths.Contains(property.Name)
                    || !seen.Add(property.Name)
                )
                {
                    continue;
                }

                result.Add(
                    CreateField([property], ComposeFieldConfig(property.Name, inline: null))
                );
            }
        }

        foreach (var explicitField in _mcpOptions.ExplicitFields)
        {
            if (
                _mcpOptions.ExcludedPaths.Contains(explicitField.PropertyPath)
                || !seen.Add(explicitField.PropertyPath)
            )
            {
                continue;
            }

            var properties = ResourcePropertyPath.GetProperties(explicitField.Selector);
            if (properties is null || properties.Length == 0)
            {
                continue;
            }

            result.Add(
                CreateField(
                    properties,
                    ComposeFieldConfig(explicitField.PropertyPath, explicitField.Configure)
                )
            );
        }

        _fields = result;
        return _fields;
    }

    private Action<McpFieldOptions>? ComposeFieldConfig(
        string path,
        Action<McpFieldOptions>? inline
    )
    {
        _mcpOptions.FieldConfigurations.TryGetValue(path, out var overrides);
        if (inline is null && overrides is null)
        {
            return null;
        }

        return options =>
        {
            inline?.Invoke(options);
            if (overrides is not null)
            {
                foreach (var action in overrides)
                {
                    action(options);
                }
            }
        };
    }

    private string? GetKey(TResource resource) => _resourceOptions.KeySelector?.Invoke(resource);

    private static IEnumerable<PropertyInfo> GetPublicReadableScalarProperties() =>
        typeof(TResource)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(prop =>
                prop.GetMethod is { IsPublic: true, IsStatic: false }
                && prop.GetIndexParameters().Length == 0
                && ResourceMcpValueConverter.IsSupportedScalarType(prop.PropertyType)
            );

    private static bool IsPropertyNullable(PropertyInfo property)
    {
        if (property.PropertyType.IsValueType)
        {
            return Nullable.GetUnderlyingType(property.PropertyType) is not null;
        }

        var context = new NullabilityInfoContext();
        var info = context.Create(property);
        return info.WriteState == NullabilityState.Nullable
            || info.ReadState == NullabilityState.Nullable;
    }

    private IResourceCreateHandler<TResource>? ResolveCreateHandler(
        ResourceMcpCreateOptions<TResource> options
    )
    {
        if (options.HandlerType is { } handlerType)
        {
            return (IResourceCreateHandler<TResource>)services.GetRequiredService(handlerType);
        }

        return services.GetRequiredService<IResourceDataSource<TResource>>()
            as IResourceCreateHandler<TResource>;
    }

    private IResourceDeleteHandler<TResource>? ResolveDeleteHandler(
        ResourceMcpDeleteOptions<TResource> options
    )
    {
        if (options.HandlerType is { } handlerType)
        {
            return (IResourceDeleteHandler<TResource>)services.GetRequiredService(handlerType);
        }

        return services.GetRequiredService<IResourceDataSource<TResource>>()
            as IResourceDeleteHandler<TResource>;
    }

    private IResourceEditHandler<TResource>? ResolveEditHandler(
        ResourceMcpEditOptions<TResource> options
    )
    {
        if (options.HandlerType is { } handlerType)
        {
            return (IResourceEditHandler<TResource>)services.GetRequiredService(handlerType);
        }

        return services.GetRequiredService<IResourceDataSource<TResource>>()
            as IResourceEditHandler<TResource>;
    }

    private IReadOnlyList<ResourceResolvedWriteField> ResolveWriteFields(
        ResourceMcpWriteFieldSet fieldSet,
        bool isCreate
    )
    {
        var result = new List<ResourceResolvedWriteField>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (fieldSet.IncludeAllScalarFields)
        {
            foreach (var property in GetPublicReadableScalarProperties())
            {
                if (
                    !property.CanWrite
                    || property.SetMethod is not { IsPublic: true, IsStatic: false }
                )
                {
                    continue;
                }

                if (
                    string.Equals(
                        property.Name,
                        _resourceOptions.KeyPropertyName,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                {
                    continue;
                }

                if (fieldSet.ExcludedPaths.Contains(property.Name) || !seen.Add(property.Name))
                {
                    continue;
                }

                result.Add(
                    CreateWriteField(
                        [property],
                        isCreate,
                        ComposeWriteFieldConfig(fieldSet, property.Name, inline: null)
                    )
                );
            }
        }

        foreach (var explicitField in fieldSet.ExplicitFields)
        {
            if (
                fieldSet.ExcludedPaths.Contains(explicitField.PropertyPath)
                || !seen.Add(explicitField.PropertyPath)
            )
            {
                continue;
            }

            var properties = ResourcePropertyPath.GetProperties(explicitField.Selector);
            if (properties is null || properties.Length == 0)
            {
                continue;
            }

            result.Add(
                CreateWriteField(
                    properties,
                    isCreate,
                    ComposeWriteFieldConfig(
                        fieldSet,
                        explicitField.PropertyPath,
                        explicitField.Configure
                    )
                )
            );
        }

        return result;
    }

    private static Action<McpWriteFieldOptions>? ComposeWriteFieldConfig(
        ResourceMcpWriteFieldSet fieldSet,
        string path,
        Action<McpWriteFieldOptions>? inline
    )
    {
        fieldSet.FieldConfigurations.TryGetValue(path, out var overrides);
        if (inline is null && overrides is null)
        {
            return null;
        }

        return options =>
        {
            inline?.Invoke(options);
            if (overrides is not null)
            {
                foreach (var action in overrides)
                {
                    action(options);
                }
            }
        };
    }

    private JsonObject SerializeRecord(TResource resource, IReadOnlyList<ResolvedField> fields)
    {
        var obj = new JsonObject();

        var key = GetKey(resource);
        if (key is not null)
        {
            obj["key"] = key;
        }

        var title = FormatTitle(resource);
        if (title is not null)
        {
            obj["title"] = title;
        }

        foreach (var field in fields)
        {
            var rawValue = ResourcePropertyPath.GetValue(resource, field.Properties);
            obj[field.JsonName] = SerializeScalar(rawValue);
        }

        return obj;
    }

    private static JsonNode? SerializeScalar(object? value)
    {
        if (value is null)
        {
            return null;
        }

        if (value is Enum e)
        {
            return JsonValue.Create(e.ToString());
        }

        return JsonSerializer.SerializeToNode(value);
    }

    private static McpToolOutcome<ResourceFilter> TranslateFilter(
        ResolvedField field,
        McpFilterCriterion criterion
    )
    {
        if (
            !ResourceMcpValueConverter.TryParseOperator(criterion.Op, out var parsedOp)
            || !field.AllowedOperators.Contains(parsedOp)
        )
        {
            var allowedStrings = field
                .AllowedOperators.Select(ResourceMcpValueConverter.ToOperatorString)
                .ToArray();
            return McpToolOutcome<ResourceFilter>.Fail(
                "invalid_filter_operator",
                $"Operator '{criterion.Op}' is not supported on field '{field.JsonName}'.",
                $"Allowed operators for '{field.JsonName}': {string.Join(", ", allowedStrings)}."
            );
        }

        if (parsedOp == ResourceFilterOperator.IsNull)
        {
            if (
                criterion.Value is null
                || criterion.Value.Value.ValueKind
                    is not (JsonValueKind.True or JsonValueKind.False)
            )
            {
                return McpToolOutcome<ResourceFilter>.Fail(
                    "invalid_filter_value",
                    $"Operator 'isNull' on field '{field.JsonName}' requires a boolean value (true or false)."
                );
            }

            return McpToolOutcome<ResourceFilter>.Ok(
                new(field.PropertyPath, parsedOp, criterion.Value.Value.GetBoolean())
            );
        }

        var underlying = Nullable.GetUnderlyingType(field.ClrType) ?? field.ClrType;

        if (parsedOp == ResourceFilterOperator.In)
        {
            if (criterion.Value is null || criterion.Value.Value.ValueKind != JsonValueKind.Array)
            {
                return McpToolOutcome<ResourceFilter>.Fail(
                    "invalid_filter_value",
                    $"Operator 'in' on field '{field.JsonName}' requires a JSON array of values."
                );
            }

            var items = new List<object?>();
            foreach (var element in criterion.Value.Value.EnumerateArray())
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
                    return McpToolOutcome<ResourceFilter>.Fail(
                        "invalid_filter_value",
                        $"Invalid value in 'in' filter for field '{field.JsonName}': {errorMessage}"
                    );
                }

                items.Add(converted);
            }

            return McpToolOutcome<ResourceFilter>.Ok(new(field.PropertyPath, parsedOp, items));
        }

        if (criterion.Value is null || criterion.Value.Value.ValueKind == JsonValueKind.Null)
        {
            if (
                parsedOp is ResourceFilterOperator.Eq or ResourceFilterOperator.Neq
                && field.IsNullable
            )
            {
                return McpToolOutcome<ResourceFilter>.Ok(new(field.PropertyPath, parsedOp, null));
            }

            return McpToolOutcome<ResourceFilter>.Fail(
                "invalid_filter_value",
                $"Filter '{field.JsonName}' with operator '{criterion.Op}' requires a non-null value."
            );
        }

        if (
            !ResourceMcpValueConverter.TryConvertValue(
                criterion.Value.Value,
                underlying,
                out var scalarValue,
                out var conversionError
            )
        )
        {
            return McpToolOutcome<ResourceFilter>.Fail(
                "invalid_filter_value",
                $"Invalid value for field '{field.JsonName}': {conversionError}"
            );
        }

        return McpToolOutcome<ResourceFilter>.Ok(new(field.PropertyPath, parsedOp, scalarValue));
    }

    private async Task<McpToolOutcome<McpMutationResult>?> TryStageCreateAsync(
        ResourceMcpCreateOptions<TResource> createOptions,
        JsonElement values,
        string? reason,
        ClaimsPrincipal user,
        string? clientName,
        string? reviewBaseUrl,
        CancellationToken cancellationToken
    )
    {
        var writeFields = GetCreateFields();
        var record = Activator.CreateInstance<TResource>();
        var appliedFields = new List<ResourceResolvedWriteField>();

        var bindError = ResourceMcpWriteBinder.ApplyValues(
            record,
            Slug,
            values,
            writeFields,
            appliedFields
        );
        if (bindError is not null)
        {
            return new(null, bindError);
        }

        var validationError = await ValidateRecordAsync(
            record,
            writeFields,
            ResourceValidationOperation.Create,
            cancellationToken
        );
        if (validationError is not null)
        {
            return new(null, validationError);
        }

        var providedPaths = new HashSet<string>(
            appliedFields.Select(f => f.PropertyPath),
            StringComparer.OrdinalIgnoreCase
        );
        var approvalContext = new McpCreateApprovalContext<TResource>(
            user,
            record,
            providedPaths,
            reason
        );

        var requiresApproval =
            createOptions.RequireApproval
            || (createOptions.ApprovalPredicate?.Invoke(approvalContext) ?? false);

        if (!requiresApproval)
        {
            return null;
        }

        var diffs = appliedFields
            .DistinctBy(f => f.JsonName, StringComparer.OrdinalIgnoreCase)
            .Select(field => new McpFieldDiff(
                field.JsonName,
                Before: null,
                After: FormatWriteFieldValue(record, field, forDisplay: true),
                Label: field.Label
            ))
            .ToArray();

        var recordTitle = FormatTitle(record);
        var summary =
            createOptions.ApprovalSummary?.Invoke(approvalContext)
            ?? (
                string.IsNullOrWhiteSpace(recordTitle)
                    ? $"Create {SingularLabel}"
                    : $"Create {SingularLabel}: {recordTitle}"
            );

        var changeRequest = CreatePendingChangeRequest(
            McpMutationOperation.Create,
            recordKey: null,
            recordTitle: recordTitle,
            summary: summary,
            reason: reason,
            user: user,
            clientName: clientName,
            payloadJson: values.GetRawText(),
            diffs: diffs,
            originalSnapshot: new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase),
            operationExpiration: createOptions.ApprovalExpiration
        );

        await approvalStore.AddAsync(changeRequest, cancellationToken);
        return BuildPendingOutcome(changeRequest, reviewBaseUrl);
    }

    private async Task<McpToolOutcome<McpMutationResult>?> TryStageDeleteAsync(
        ResourceMcpDeleteOptions<TResource> deleteOptions,
        string key,
        string? reason,
        ClaimsPrincipal user,
        string? clientName,
        string? reviewBaseUrl,
        CancellationToken cancellationToken
    )
    {
        var record = await FindRecordAsync(key, cancellationToken);
        if (record is null)
        {
            return McpToolOutcome<McpMutationResult>.Fail(
                "not_found",
                $"No '{SingularLabel}' record was found with key '{key}'."
            );
        }

        var approvalContext = new McpDeleteApprovalContext<TResource>(user, record, reason);
        var requiresApproval =
            deleteOptions.RequireApproval
            || (deleteOptions.ApprovalPredicate?.Invoke(approvalContext) ?? false);

        if (!requiresApproval)
        {
            return null;
        }

        var readFields = GetFields();
        var diffs = new List<McpFieldDiff>(readFields.Count);
        var snapshot = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in readFields)
        {
            diffs.Add(
                new(
                    field.JsonName,
                    FormatReadFieldValue(record, field, forDisplay: true),
                    After: null,
                    Label: field.Label
                )
            );
            snapshot[field.JsonName] = FormatReadFieldValue(record, field, forDisplay: false);
        }

        var recordKey = GetKey(record) ?? key;
        var recordTitle = FormatTitle(record);
        var summary =
            deleteOptions.ApprovalSummary?.Invoke(approvalContext)
            ?? (
                string.IsNullOrWhiteSpace(recordTitle)
                    ? $"Delete {SingularLabel} #{recordKey}"
                    : $"Delete {SingularLabel} #{recordKey} ({recordTitle})"
            );

        var changeRequest = CreatePendingChangeRequest(
            McpMutationOperation.Delete,
            recordKey: recordKey,
            recordTitle: recordTitle,
            summary: summary,
            reason: reason,
            user: user,
            clientName: clientName,
            payloadJson: null,
            diffs: diffs,
            originalSnapshot: snapshot,
            operationExpiration: deleteOptions.ApprovalExpiration
        );

        await approvalStore.AddAsync(changeRequest, cancellationToken);
        return BuildPendingOutcome(changeRequest, reviewBaseUrl);
    }

    private async Task<McpToolOutcome<McpMutationResult>?> TryStageUpdateAsync(
        ResourceMcpEditOptions<TResource> editOptions,
        string key,
        JsonElement values,
        string? reason,
        ClaimsPrincipal user,
        string? clientName,
        string? reviewBaseUrl,
        CancellationToken cancellationToken
    )
    {
        var handler = ResolveEditHandler(editOptions);
        if (handler is null)
        {
            return McpToolOutcome<McpMutationResult>.Fail(
                "handler_not_configured",
                $"No edit handler is configured for '{Slug}'. Implement IResourceEditHandler<{typeof(TResource).Name}> on the data source or pass a handler type to AllowEdit<THandler>()."
            );
        }

        var writeFields = GetEditFields();
        var record = await handler.FindAsync(key, cancellationToken);
        if (record is null)
        {
            return McpToolOutcome<McpMutationResult>.Fail(
                "not_found",
                $"No '{SingularLabel}' record was found with key '{key}'."
            );
        }

        // Snapshot original values before mutating the loaded record
        var beforeDisplayByField = new Dictionary<string, string?>(
            StringComparer.OrdinalIgnoreCase
        );
        var beforeCanonicalByField = new Dictionary<string, string?>(
            StringComparer.OrdinalIgnoreCase
        );
        foreach (var field in writeFields)
        {
            beforeDisplayByField[field.JsonName] = FormatWriteFieldValue(
                record,
                field,
                forDisplay: true
            );
            beforeCanonicalByField[field.JsonName] = FormatWriteFieldValue(
                record,
                field,
                forDisplay: false
            );
        }

        var originalRecordKey = GetKey(record) ?? key;
        var originalRecordTitle = FormatTitle(record);

        // Only call FindAsync a second time when a delegate requires a separate Original instance
        TResource? original = null;
        if (editOptions.ApprovalPredicate is not null || editOptions.ApprovalSummary is not null)
        {
            original = await handler.FindAsync(key, cancellationToken);
            if (original is null)
            {
                return McpToolOutcome<McpMutationResult>.Fail(
                    "not_found",
                    $"No '{SingularLabel}' record was found with key '{key}'."
                );
            }
        }

        var appliedFields = new List<ResourceResolvedWriteField>();
        var bindError = ResourceMcpWriteBinder.ApplyValues(
            record,
            Slug,
            values,
            writeFields,
            appliedFields
        );
        if (bindError is not null)
        {
            return new(null, bindError);
        }

        var validationError = await ValidateRecordAsync(
            record,
            writeFields,
            ResourceValidationOperation.Edit,
            cancellationToken
        );
        if (validationError is not null)
        {
            return new(null, validationError);
        }

        var modifiedPaths = new HashSet<string>(
            appliedFields.Select(f => f.PropertyPath),
            StringComparer.OrdinalIgnoreCase
        );
        McpEditApprovalContext<TResource>? approvalContext =
            original is not null
                ? new(user, original, record, modifiedPaths, reason)
                : null;

        var requiresApproval =
            editOptions.RequireApproval
            || (approvalContext is not null && (editOptions.ApprovalPredicate?.Invoke(approvalContext) ?? false));

        if (!requiresApproval)
        {
            return null;
        }

        var distinctFields = appliedFields
            .DistinctBy(f => f.JsonName, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var diffs = new List<McpFieldDiff>(distinctFields.Length);
        var snapshot = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in distinctFields)
        {
            var beforeDisplay = beforeDisplayByField.GetValueOrDefault(field.JsonName);
            var afterDisplay = FormatWriteFieldValue(record, field, forDisplay: true);
            diffs.Add(new(field.JsonName, beforeDisplay, afterDisplay, field.Label));
            snapshot[field.JsonName] = beforeCanonicalByField.GetValueOrDefault(field.JsonName);
        }

        var summary =
            (approvalContext is not null ? editOptions.ApprovalSummary?.Invoke(approvalContext) : null)
            ?? (
                string.IsNullOrWhiteSpace(originalRecordTitle)
                    ? $"Update {SingularLabel} #{originalRecordKey}"
                    : $"Update {SingularLabel} #{originalRecordKey} ({originalRecordTitle})"
            );

        var changeRequest = CreatePendingChangeRequest(
            McpMutationOperation.Update,
            recordKey: originalRecordKey,
            recordTitle: originalRecordTitle,
            summary: summary,
            reason: reason,
            user: user,
            clientName: clientName,
            payloadJson: values.GetRawText(),
            diffs: diffs,
            originalSnapshot: snapshot,
            operationExpiration: editOptions.ApprovalExpiration
        );

        await approvalStore.AddAsync(changeRequest, cancellationToken);
        return BuildPendingOutcome(changeRequest, reviewBaseUrl);
    }

    private async Task<McpError?> ValidateRecordAsync(
        TResource resource,
        IReadOnlyList<ResourceResolvedWriteField> writeFields,
        ResourceValidationOperation operation,
        CancellationToken cancellationToken
    )
    {
        var allErrors = ResourceMcpWriteBinder.ValidateDataAnnotations(
            resource,
            writeFields,
            services
        );

        var validatorErrors = await resourceValidator.ValidateAsync(
            resource,
            operation,
            cancellationToken
        );

        foreach (var err in validatorErrors)
        {
            allErrors.Add(
                new(
                    string.IsNullOrWhiteSpace(err.FieldName)
                        ? null
                        : ResourceMcpValueConverter.ToCamelPath(err.FieldName),
                    err.Message
                )
            );
        }

        return allErrors.Count > 0 ? BuildValidationError(allErrors) : null;
    }

    private sealed record ResolvedField(
        string PropertyPath,
        string JsonName,
        string Label,
        PropertyInfo[] Properties,
        Type ClrType,
        string SchemaType,
        string? Format,
        bool IsNullable,
        string? Description,
        IReadOnlyList<string>? EnumValues,
        bool Filterable,
        IReadOnlyList<ResourceFilterOperator> AllowedOperators,
        bool Sortable
    )
    {
        public LambdaExpression BuildSelector()
        {
            var parameter = Expression.Parameter(typeof(TResource), "resource");
            Expression body = parameter;
            foreach (var prop in Properties)
            {
                body = Expression.Property(body, prop);
            }

            return Expression.Lambda(body, parameter);
        }
    }
}
