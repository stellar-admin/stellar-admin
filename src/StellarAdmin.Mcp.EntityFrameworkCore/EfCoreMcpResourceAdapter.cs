using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StellarAdmin.EntityFrameworkCore;
using StellarAdmin.Resources;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Mcp.EntityFrameworkCore;

internal sealed class EfCoreMcpResourceAdapter<TEntity>(
    IServiceProvider services,
    EfCoreContexts contexts,
    IOptions<StellarAdminMcpOptions> mcpGlobalOptions,
    IOptions<ResourceOptions<TEntity>> resourceOptions,
    IOptions<EfCoreResourceOptions<TEntity>> efCoreOptions,
    IOptions<EfCoreResourceMcpOptions<TEntity>> mcpOptions,
    EfCoreMcpMetadata<TEntity> metadata,
    ResourceReferences references,
    ResourceRegistry resourceRegistry,
    ResourceValidator resourceValidator,
    IAuthorizationPolicyProvider policyProvider,
    IMcpApprovalStore approvalStore,
    ILogger<EfCoreMcpResourceAdapter<TEntity>> logger
) : IMcpResourceAdapter, IMcpOperationAuthorizer
    where TEntity : class
{
    private const string InMemoryProviderName = "Microsoft.EntityFrameworkCore.InMemory";

    private static readonly Func<IQueryable<TEntity>, IQueryable<TEntity>>? AsSplitQueryDelegate =
        CreateAsSplitQuery();

    private static readonly Func<DatabaseFacade, bool>? IsRelationalDatabase = CreateIsRelational();

    private readonly EfCoreResourceOptions<TEntity> _efCoreOptions = efCoreOptions.Value;
    private readonly StellarAdminMcpOptions _mcpGlobalOptions = mcpGlobalOptions.Value;
    private readonly EfCoreResourceMcpOptions<TEntity> _mcpOptions = mcpOptions.Value;
    private readonly ResourceOptions<TEntity> _resourceOptions = resourceOptions.Value;

    private DbContext? _db;

    public string Slug => metadata.Slug;

    public string SingularLabel => _resourceOptions.SingularLabel;

    public string PluralLabel => _resourceOptions.PluralLabel;

    public string? Description => _mcpOptions.Description;

    public bool HasApprovals =>
        !_mcpGlobalOptions.ReadOnly
        && (
            _mcpOptions.Create is { RequireApproval: true } or { ApprovalPredicate: not null }
            || _mcpOptions.Edit is { RequireApproval: true } or { ApprovalPredicate: not null }
            || _mcpOptions.Delete is { RequireApproval: true } or { ApprovalPredicate: not null }
        );

    private DbContext Db => _db ??= contexts.Get<TEntity>(services);

    private int DefaultPageSize =>
        Math.Min(_mcpOptions.DefaultPageSize ?? _mcpGlobalOptions.DefaultPageSize, MaxPageSize);

    private int MaxPageSize => _mcpOptions.MaxPageSize ?? _mcpGlobalOptions.MaxPageSize;

    public async Task<bool> AuthorizeAsync(
        ClaimsPrincipal user,
        IAuthorizationService authorizationService,
        CancellationToken cancellationToken
    )
    {
        var metadata = new List<object>();
        metadata.AddRange(resourceRegistry.GetAuthorizationMetadata<TEntity>(services));
        metadata.AddRange(_mcpOptions.AuthorizationMetadata);

        return await AuthorizeMetadataAsync(metadata, user, authorizationService);
    }

    public Task<bool> AuthorizeOperationAsync(
        McpMutationOperation operation,
        ClaimsPrincipal user,
        IAuthorizationService? authorizationService,
        CancellationToken cancellationToken
    )
    {
        if (_mcpGlobalOptions.ReadOnly)
        {
            return Task.FromResult(false);
        }

        var authMetadata = operation switch
        {
            McpMutationOperation.Create => _mcpOptions.Create?.AuthorizationMetadata,
            McpMutationOperation.Update => _mcpOptions.Edit?.AuthorizationMetadata,
            McpMutationOperation.Delete => _mcpOptions.Delete?.AuthorizationMetadata,
            _ => null,
        };

        return authMetadata is null
            ? Task.FromResult(false)
            : AuthorizeMetadataAsync(authMetadata, user, authorizationService);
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
                ToCamelPath(configuredSort.PropertyPath),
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
                f.ReferenceResourceSlug,
                f.Filterable,
                f.Filterable ? f.AllowedOperators : [],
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
                        f.ReferenceResourceSlug,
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
                        f.ReferenceResourceSlug,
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

    public async Task<McpToolOutcome<McpListResult>> ListAsync(
        McpListRequest request,
        CancellationToken cancellationToken
    )
    {
        var fields = GetFields();
        var fieldsByName = fields.ToDictionary(f => f.JsonName, StringComparer.OrdinalIgnoreCase);

        // Validate projected fields if provided
        IReadOnlyList<EfCoreMcpResolvedField> projectedFields = fields;
        if (request.Fields is { Count: > 0 })
        {
            var selected = new List<EfCoreMcpResolvedField>();
            var unknown = new List<string>();
            foreach (var name in request.Fields)
            {
                if (fieldsByName.TryGetValue(name, out var resolved))
                {
                    if (!selected.Contains(resolved))
                    {
                        selected.Add(resolved);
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
                    "invalid_fields",
                    $"Unknown field(s) requested on '{Slug}': {string.Join(", ", unknown)}.",
                    $"Valid fields for '{Slug}': {string.Join(", ", fields.Select(f => f.JsonName))}."
                );
            }

            projectedFields = selected;
        }

        // Start query and apply resource-level OnQuerying
        IQueryable<TEntity> query = Db.Set<TEntity>().AsNoTracking();
        query = await _efCoreOptions.QueryAsync(
            Db,
            services,
            query,
            EfCoreQueryKind.List,
            cancellationToken
        );

        // Scope
        var (effectiveScopes, effectiveDefaultScope) = GetEffectiveScopes();
        string? appliedScopeKey = null;
        if (!string.IsNullOrWhiteSpace(request.Scope))
        {
            var scope = effectiveScopes.FirstOrDefault(s =>
                string.Equals(s.Key, request.Scope, StringComparison.OrdinalIgnoreCase)
            );
            if (scope is null)
            {
                var hint =
                    effectiveScopes.Count > 0
                        ? $"Available scopes for '{Slug}': {string.Join(", ", effectiveScopes.Select(s => s.Key))}."
                        : $"Resource '{Slug}' does not define any scopes.";
                return McpToolOutcome<McpListResult>.Fail(
                    "invalid_scope",
                    $"Unknown scope '{request.Scope}' on resource '{Slug}'.",
                    hint
                );
            }

            appliedScopeKey = scope.Key;
            if (scope.Filter is not null)
            {
                query = query.Where(scope.Filter);
            }
        }
        else if (!string.IsNullOrWhiteSpace(effectiveDefaultScope))
        {
            var defaultScope = effectiveScopes.FirstOrDefault(s =>
                string.Equals(s.Key, effectiveDefaultScope, StringComparison.OrdinalIgnoreCase)
            );
            if (defaultScope is not null)
            {
                appliedScopeKey = defaultScope.Key;
                if (defaultScope.Filter is not null)
                {
                    query = query.Where(defaultScope.Filter);
                }
            }
        }

        // Search
        var effectiveSearch = GetEffectiveSearch();
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            if (effectiveSearch is null)
            {
                return McpToolOutcome<McpListResult>.Fail(
                    "search_not_enabled",
                    $"Free-text search is not enabled on resource '{Slug}'.",
                    "Use the 'filters' parameter with filterable fields instead, or call describe_resource to inspect available filters."
                );
            }

            query = query.Where(effectiveSearch.Predicate(request.Search.Trim()));
        }

        // Filters (flat AND-ed predicates)
        if (request.Filters is { Count: > 0 })
        {
            foreach (var filter in request.Filters)
            {
                if (!fieldsByName.TryGetValue(filter.Field, out var field))
                {
                    var filterableNames = fields.Where(f => f.Filterable).Select(f => f.JsonName);
                    return McpToolOutcome<McpListResult>.Fail(
                        "invalid_filter_field",
                        $"Unknown filter field '{filter.Field}' on resource '{Slug}'.",
                        $"Filterable fields for '{Slug}': {string.Join(", ", filterableNames)}."
                    );
                }

                if (!field.Filterable)
                {
                    var filterableNames = fields.Where(f => f.Filterable).Select(f => f.JsonName);
                    return McpToolOutcome<McpListResult>.Fail(
                        "field_not_filterable",
                        $"Field '{field.JsonName}' on resource '{Slug}' is not filterable.",
                        $"Filterable fields for '{Slug}': {string.Join(", ", filterableNames)}."
                    );
                }

                var predicateOutcome = EfCoreMcpFilterBuilder.BuildPredicate<TEntity>(
                    field.Properties,
                    field.JsonName,
                    filter.Op,
                    filter.Value,
                    field.IsNullable,
                    field.AllowedOperators
                );
                if (!predicateOutcome.IsSuccess)
                {
                    return McpToolOutcome<McpListResult>.Fail(
                        predicateOutcome.Error!.Error,
                        predicateOutcome.Error.Message,
                        predicateOutcome.Error.Hint
                    );
                }

                query = query.Where(predicateOutcome.Value!);
            }
        }

        // Validate sort before querying the database
        LambdaExpression? sortSelector = null;
        var sortDirection = ResourceSortDirection.Ascending;
        if (request.Sort is { Field: not null and not "" })
        {
            if (!fieldsByName.TryGetValue(request.Sort.Field, out var sortField))
            {
                var sortableNames = fields.Where(f => f.Sortable).Select(f => f.JsonName);
                return McpToolOutcome<McpListResult>.Fail(
                    "invalid_sort_field",
                    $"Unknown sort field '{request.Sort.Field}' on resource '{Slug}'.",
                    $"Sortable fields for '{Slug}': {string.Join(", ", sortableNames)}."
                );
            }

            if (!sortField.Sortable)
            {
                var sortableNames = fields.Where(f => f.Sortable).Select(f => f.JsonName);
                return McpToolOutcome<McpListResult>.Fail(
                    "field_not_sortable",
                    $"Field '{sortField.JsonName}' on resource '{Slug}' is not sortable.",
                    $"Sortable fields for '{Slug}': {string.Join(", ", sortableNames)}."
                );
            }

            var directionText = request.Sort.Direction?.Trim().ToLowerInvariant();
            if (directionText is not (null or "" or "asc" or "desc"))
            {
                return McpToolOutcome<McpListResult>.Fail(
                    "invalid_sort_direction",
                    $"Invalid sort direction '{request.Sort.Direction}'.",
                    "Use 'asc' or 'desc'."
                );
            }

            sortSelector = sortField.Selector;
            sortDirection =
                directionText == "desc"
                    ? ResourceSortDirection.Descending
                    : ResourceSortDirection.Ascending;
        }
        else if (_mcpOptions.DefaultSort is { } defaultSort)
        {
            sortSelector = defaultSort.Selector;
            sortDirection = defaultSort.Direction;
        }

        // Paging
        var page = Math.Max(1, request.Page ?? 1);
        var pageSize = Math.Clamp(request.PageSize ?? DefaultPageSize, 1, MaxPageSize);
        var skip = (page - 1) * pageSize;

        var totalCount = await query.LongCountAsync(cancellationToken);
        if (totalCount == 0 || skip >= totalCount)
        {
            return McpToolOutcome<McpListResult>.Ok(
                new(Slug, appliedScopeKey, page, pageSize, totalCount, false, [])
            );
        }

        // Sort
        if (sortSelector is not null)
        {
            query = EfCoreOrdering.Order(query, sortSelector, sortDirection);
        }

        // Includes for projected references and title expression
        query = ApplyIncludes(query, projectedFields);

        var entities = await query.Skip(skip).Take(pageSize).ToListAsync(cancellationToken);
        var records = entities.Select(e => SerializeRecord(e, projectedFields)).ToArray();
        var hasMore = skip + entities.Count < totalCount;

        return McpToolOutcome<McpListResult>.Ok(
            new(Slug, appliedScopeKey, page, pageSize, totalCount, hasMore, records)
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
                $"A non-empty 'key' is required to fetch a record from '{Slug}'."
            );
        }

        if (!EfCoreResourceKey.TryCreatePredicate<TEntity>(Db, key, out var keyPredicate))
        {
            return McpToolOutcome<McpRecordResult>.Fail(
                "not_found",
                $"No '{SingularLabel}' record was found with key '{key}'."
            );
        }

        var fields = GetFields();
        IQueryable<TEntity> query = Db.Set<TEntity>().AsNoTracking();
        query = await _efCoreOptions.QueryAsync(
            Db,
            services,
            query,
            EfCoreQueryKind.Read,
            cancellationToken
        );
        query = ApplyIncludes(query, fields);

        var entity = await query.FirstOrDefaultAsync(keyPredicate, cancellationToken);
        if (entity is null)
        {
            return McpToolOutcome<McpRecordResult>.Fail(
                "not_found",
                $"No '{SingularLabel}' record was found with key '{key}'."
            );
        }

        var recordKey = GetKey(entity) ?? key;
        var title = FormatTitle(entity);
        var recordJson = SerializeRecord(entity, fields);

        return McpToolOutcome<McpRecordResult>.Ok(new(Slug, recordKey, title, recordJson));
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

    private async Task<McpToolOutcome<McpMutationResult>?> TryStageCreateAsync(
        EfCoreMcpCreateOptions<TEntity> createOptions,
        JsonElement values,
        string? reason,
        ClaimsPrincipal user,
        string? clientName,
        string? reviewBaseUrl,
        CancellationToken cancellationToken
    )
    {
        var writeFields = GetCreateFields();
        var events = createOptions.Events;
        var resourceEvents = _efCoreOptions.Events.GetEvents(services);
        var hasResourceCreating = resourceEvents is { HasCreating: true };
        var appliedFields = new List<ResolvedWriteField>();
        var keepTracked = false;

        try
        {
            var entity = Activator.CreateInstance<TEntity>();
            if (events is not null)
            {
                await events.InitializedAsync(new(Db, entity, entity, services), cancellationToken);
            }

            var bindError = await EfCoreMcpWriteBinder.ApplyValuesAsync(
                Db,
                entity,
                Slug,
                values,
                writeFields,
                cancellationToken,
                appliedFields
            );
            if (bindError is not null)
            {
                return new(null, bindError);
            }

            var validationError = await ValidateEntityAsync(
                entity,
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
            var approvalContext = new McpCreateApprovalContext<TEntity>(
                user,
                entity,
                providedPaths,
                reason
            );

            var requiresApproval =
                createOptions.RequireApproval
                || (createOptions.ApprovalPredicate?.Invoke(approvalContext) ?? false);

            if (!requiresApproval)
            {
                if (events is null && !hasResourceCreating)
                {
                    keepTracked = true;
                    return await SavePreparedCreateAsync(entity, resourceEvents, cancellationToken);
                }

                return null;
            }

            var diffs = appliedFields
                .DistinctBy(f => f.JsonName, StringComparer.OrdinalIgnoreCase)
                .Select(f => new McpFieldDiff(
                    f.JsonName,
                    null,
                    FormatWriteFieldValue(entity, f, forDisplay: true),
                    f.Label
                ))
                .ToArray();

            var proposedTitle = FormatTitle(entity);
            var summary =
                createOptions.ApprovalSummary?.Invoke(approvalContext)
                ?? (
                    string.IsNullOrWhiteSpace(proposedTitle)
                        ? $"Create {SingularLabel}"
                        : $"Create {SingularLabel}: {proposedTitle}"
                );

            var changeRequest = CreatePendingChangeRequest(
                McpMutationOperation.Create,
                recordKey: null,
                recordTitle: proposedTitle,
                summary,
                reason,
                user,
                clientName,
                values.GetRawText(),
                diffs,
                new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase),
                createOptions.ApprovalExpiration
            );

            await approvalStore.AddAsync(changeRequest, cancellationToken);
            return BuildPendingOutcome(changeRequest, reviewBaseUrl);
        }
        finally
        {
            if (!keepTracked)
            {
                Db.ChangeTracker.Clear();
            }
        }
    }

    private async Task<McpToolOutcome<McpMutationResult>> SavePreparedCreateAsync(
        TEntity entity,
        EfCoreResourceEvents<TEntity>? resourceEvents,
        CancellationToken cancellationToken
    )
    {
        try
        {
            Db.Set<TEntity>().Add(entity);
            await Db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            Db.ChangeTracker.Clear();
            logger.LogWarning(
                exception,
                "The database refused to create {Entity}.",
                typeof(TEntity).Name
            );
            return McpToolOutcome<McpMutationResult>.Fail(
                "database_error",
                $"The database refused to create the '{SingularLabel}' record. A unique constraint or foreign key may have been violated."
            );
        }
        catch
        {
            Db.ChangeTracker.Clear();
            throw;
        }

        return await FinalizeCreateAsync(entity, resourceEvents, events: null, cancellationToken);
    }

    private async Task<McpToolOutcome<McpMutationResult>> ExecuteCreateDirectAsync(
        EfCoreMcpCreateOptions<TEntity> createOptions,
        JsonElement values,
        CancellationToken cancellationToken
    )
    {
        var writeFields = GetCreateFields();
        var events = createOptions.Events;
        var resourceEvents = _efCoreOptions.Events.GetEvents(services);
        var hasResourceCreating = resourceEvents is { HasCreating: true };

        TEntity savedEntity;
        try
        {
            var (context, error) = await ExecuteWriteAsync(
                events is not null || hasResourceCreating,
                async ct =>
                {
                    var entity = Activator.CreateInstance<TEntity>();
                    if (events is not null)
                    {
                        await events.InitializedAsync(new(Db, entity, entity, services), ct);
                    }

                    var bindError = await EfCoreMcpWriteBinder.ApplyValuesAsync(
                        Db,
                        entity,
                        Slug,
                        values,
                        writeFields,
                        ct
                    );
                    if (bindError is not null)
                    {
                        return (null, bindError);
                    }

                    Db.Set<TEntity>().Add(entity);
                    var saveContext = new EfCoreSaveContext<TEntity, TEntity>(
                        Db,
                        entity,
                        entity,
                        services
                    );

                    if (events is not null)
                    {
                        await events.CreatingAsync(saveContext, ct);
                        if (saveContext.Errors.Count > 0)
                        {
                            return (saveContext, BuildValidationError(saveContext.Errors));
                        }
                    }

                    if (hasResourceCreating && !saveContext.IsHandled)
                    {
                        var resourceSaveContext = new EfCoreSaveContext<TEntity>(
                            Db,
                            saveContext.SavedEntity,
                            services
                        );
                        await resourceEvents!.CreatingAsync(resourceSaveContext, ct);
                        if (resourceSaveContext.Replacement is { } replacement)
                        {
                            saveContext.ReplaceWith(replacement);
                        }

                        if (resourceSaveContext.Errors.Count > 0)
                        {
                            return (saveContext, BuildValidationError(resourceSaveContext.Errors));
                        }

                        if (resourceSaveContext.IsHandled)
                        {
                            saveContext.Handled();
                        }
                    }

                    if (!saveContext.IsHandled)
                    {
                        var validationError = await ValidateEntityAsync(
                            saveContext.SavedEntity,
                            ResourceValidationOperation.Create,
                            ct
                        );
                        if (validationError is not null)
                        {
                            return (saveContext, validationError);
                        }

                        await Db.SaveChangesAsync(ct);
                    }

                    return (saveContext, null);
                },
                cancellationToken
            );

            if (error is not null)
            {
                return new(null, error);
            }

            savedEntity = context!.SavedEntity;
        }
        catch (DbUpdateException exception)
        {
            Db.ChangeTracker.Clear();
            logger.LogWarning(
                exception,
                "The database refused to create {Entity}.",
                typeof(TEntity).Name
            );
            return McpToolOutcome<McpMutationResult>.Fail(
                "database_error",
                $"The database refused to create the '{SingularLabel}' record. A unique constraint or foreign key may have been violated."
            );
        }
        catch
        {
            Db.ChangeTracker.Clear();
            throw;
        }

        return await FinalizeCreateAsync(savedEntity, resourceEvents, events, cancellationToken);
    }

    private async Task<McpToolOutcome<McpMutationResult>> FinalizeCreateAsync(
        TEntity savedEntity,
        EfCoreResourceEvents<TEntity>? resourceEvents,
        EfCoreCreateEvents<TEntity, TEntity>? events,
        CancellationToken cancellationToken
    )
    {
        if (resourceEvents is { HasCreated: true })
        {
            await RunPostSaveEventAsync(
                () =>
                    resourceEvents.CreatedAsync(new(Db, savedEntity, services), cancellationToken),
                "created",
                cancellationToken
            );
        }

        if (events is not null)
        {
            await RunPostSaveEventAsync(
                () =>
                    events.CreatedAsync(
                        new(Db, savedEntity, savedEntity, services),
                        cancellationToken
                    ),
                "created",
                cancellationToken
            );
        }

        var savedKey = GetKey(savedEntity) ?? string.Empty;
        var fetched = await GetAsync(savedKey, cancellationToken);
        if (fetched.IsSuccess)
        {
            return McpToolOutcome<McpMutationResult>.Ok(
                new(Slug, "created", fetched.Value!.Key, fetched.Value.Title, fetched.Value.Record)
            );
        }

        return McpToolOutcome<McpMutationResult>.Ok(
            new(
                Slug,
                "created",
                savedKey,
                FormatTitle(savedEntity),
                SerializeRecord(savedEntity, GetFields())
            )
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

        if (!EfCoreResourceKey.TryCreatePredicate<TEntity>(Db, key, out var keyPredicate))
        {
            return McpToolOutcome<McpMutationResult>.Fail(
                "not_found",
                $"No '{SingularLabel}' record was found with key '{key}'."
            );
        }

        if (editOptions.RequireApproval || editOptions.ApprovalPredicate is not null)
        {
            var staged = await TryStageUpdateAsync(
                editOptions,
                key,
                keyPredicate,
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

        return await ExecuteUpdateDirectAsync(
            editOptions,
            key,
            keyPredicate,
            values,
            cancellationToken
        );
    }

    private async Task<McpToolOutcome<McpMutationResult>?> TryStageUpdateAsync(
        EfCoreMcpEditOptions<TEntity> editOptions,
        string key,
        Expression<Func<TEntity, bool>> keyPredicate,
        JsonElement values,
        string? reason,
        ClaimsPrincipal user,
        string? clientName,
        string? reviewBaseUrl,
        CancellationToken cancellationToken
    )
    {
        var writeFields = GetEditFields();
        var events = editOptions.Events;
        var resourceEvents = _efCoreOptions.Events.GetEvents(services);
        var hasResourceUpdating = resourceEvents is { HasUpdating: true };
        var appliedFields = new List<ResolvedWriteField>();
        var keepTracked = false;

        try
        {
            IQueryable<TEntity> baseQuery = Db.Set<TEntity>();
            baseQuery = await _efCoreOptions.QueryAsync(
                Db,
                services,
                baseQuery,
                EfCoreQueryKind.Write,
                cancellationToken
            );

            baseQuery = IncludeWritableCollections(baseQuery, writeFields);

            var entity = await baseQuery.FirstOrDefaultAsync(keyPredicate, cancellationToken);
            if (entity is null)
            {
                return McpToolOutcome<McpMutationResult>.Fail(
                    "not_found",
                    $"No '{SingularLabel}' record was found with key '{key}'."
                );
            }

            // Snapshot original values before mutating the tracked entity
            var beforeDisplayByField = new Dictionary<string, string?>(
                StringComparer.OrdinalIgnoreCase
            );
            var beforeCanonicalByField = new Dictionary<string, string?>(
                StringComparer.OrdinalIgnoreCase
            );
            foreach (var field in writeFields)
            {
                beforeDisplayByField[field.JsonName] = FormatWriteFieldValue(
                    entity,
                    field,
                    forDisplay: true
                );
                beforeCanonicalByField[field.JsonName] = FormatWriteFieldValue(
                    entity,
                    field,
                    forDisplay: false
                );
            }

            var originalRecordKey = GetKey(entity) ?? key;
            var originalRecordTitle = FormatTitle(entity);

            // Only fetch a separate untracked Original instance when a delegate needs it
            TEntity? original = null;
            if (editOptions.ApprovalPredicate is not null || editOptions.ApprovalSummary is not null)
            {
                original = await baseQuery
                    .AsNoTracking()
                    .FirstOrDefaultAsync(keyPredicate, cancellationToken);
                if (original is null)
                {
                    return McpToolOutcome<McpMutationResult>.Fail(
                        "not_found",
                        $"No '{SingularLabel}' record was found with key '{key}'."
                    );
                }
            }

            if (events is not null)
            {
                await events.LoadedAsync(new(Db, entity, entity, services), cancellationToken);
            }

            var bindError = await EfCoreMcpWriteBinder.ApplyValuesAsync(
                Db,
                entity,
                Slug,
                values,
                writeFields,
                cancellationToken,
                appliedFields
            );
            if (bindError is not null)
            {
                return new(null, bindError);
            }

            var validationError = await ValidateEntityAsync(
                entity,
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
            McpEditApprovalContext<TEntity>? approvalContext =
                original is not null
                    ? new(user, original, entity, modifiedPaths, reason)
                    : null;

            var requiresApproval =
                editOptions.RequireApproval
                || (
                    approvalContext is not null
                    && (editOptions.ApprovalPredicate?.Invoke(approvalContext) ?? false)
                );

            if (!requiresApproval)
            {
                if (events is null && !hasResourceUpdating)
                {
                    keepTracked = true;
                    return await SavePreparedUpdateAsync(
                        entity,
                        key,
                        resourceEvents,
                        cancellationToken
                    );
                }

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
                var afterDisplay = FormatWriteFieldValue(entity, field, forDisplay: true);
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
                originalRecordKey,
                originalRecordTitle,
                summary,
                reason,
                user,
                clientName,
                values.GetRawText(),
                diffs,
                snapshot,
                editOptions.ApprovalExpiration
            );

            await approvalStore.AddAsync(changeRequest, cancellationToken);
            return BuildPendingOutcome(changeRequest, reviewBaseUrl);
        }
        finally
        {
            if (!keepTracked)
            {
                Db.ChangeTracker.Clear();
            }
        }
    }

    private async Task<McpToolOutcome<McpMutationResult>> SavePreparedUpdateAsync(
        TEntity entity,
        string key,
        EfCoreResourceEvents<TEntity>? resourceEvents,
        CancellationToken cancellationToken
    )
    {
        try
        {
            await Db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            Db.ChangeTracker.Clear();
            var existing = await GetAsync(key, cancellationToken);
            return existing.IsSuccess
                ? McpToolOutcome<McpMutationResult>.Fail(
                    "concurrency_conflict",
                    $"Record '{key}' on '{Slug}' changed concurrently. Reload it with get_record and try again."
                )
                : McpToolOutcome<McpMutationResult>.Fail(
                    "not_found",
                    $"No '{SingularLabel}' record was found with key '{key}'."
                );
        }
        catch (DbUpdateException exception)
        {
            Db.ChangeTracker.Clear();
            logger.LogWarning(
                exception,
                "The database refused to update {Entity} {Key}.",
                typeof(TEntity).Name,
                key
            );
            return McpToolOutcome<McpMutationResult>.Fail(
                "database_error",
                $"The database refused to update '{SingularLabel}' record '{key}'. A unique constraint or foreign key may have been violated."
            );
        }
        catch
        {
            Db.ChangeTracker.Clear();
            throw;
        }

        return await FinalizeUpdateAsync(
            entity,
            key,
            resourceEvents,
            events: null,
            cancellationToken
        );
    }

    private async Task<McpToolOutcome<McpMutationResult>> ExecuteUpdateDirectAsync(
        EfCoreMcpEditOptions<TEntity> editOptions,
        string key,
        Expression<Func<TEntity, bool>> keyPredicate,
        JsonElement values,
        CancellationToken cancellationToken
    )
    {
        var writeFields = GetEditFields();
        var events = editOptions.Events;
        var resourceEvents = _efCoreOptions.Events.GetEvents(services);
        var hasResourceUpdating = resourceEvents is { HasUpdating: true };

        TEntity savedEntity;
        try
        {
            var (context, error) = await ExecuteWriteAsync(
                events is not null || hasResourceUpdating,
                async ct =>
                {
                    IQueryable<TEntity> query = Db.Set<TEntity>();
                    query = await _efCoreOptions.QueryAsync(
                        Db,
                        services,
                        query,
                        EfCoreQueryKind.Write,
                        ct
                    );

                    query = IncludeWritableCollections(query, writeFields);

                    var entity = await query.FirstOrDefaultAsync(keyPredicate, ct);
                    if (entity is null)
                    {
                        return (
                            null,
                            new McpError(
                                "not_found",
                                $"No '{SingularLabel}' record was found with key '{key}'."
                            )
                        );
                    }

                    if (events is not null)
                    {
                        await events.LoadedAsync(new(Db, entity, entity, services), ct);
                    }

                    var bindError = await EfCoreMcpWriteBinder.ApplyValuesAsync(
                        Db,
                        entity,
                        Slug,
                        values,
                        writeFields,
                        ct
                    );
                    if (bindError is not null)
                    {
                        return (null, bindError);
                    }

                    var saveContext = new EfCoreSaveContext<TEntity, TEntity>(
                        Db,
                        entity,
                        entity,
                        services
                    );

                    if (events is not null)
                    {
                        await events.UpdatingAsync(saveContext, ct);
                        if (saveContext.Errors.Count > 0)
                        {
                            return (saveContext, BuildValidationError(saveContext.Errors));
                        }
                    }

                    if (hasResourceUpdating && !saveContext.IsHandled)
                    {
                        var resourceSaveContext = new EfCoreSaveContext<TEntity>(
                            Db,
                            saveContext.SavedEntity,
                            services
                        );
                        await resourceEvents!.UpdatingAsync(resourceSaveContext, ct);
                        if (resourceSaveContext.Replacement is { } replacement)
                        {
                            saveContext.ReplaceWith(replacement);
                        }

                        if (resourceSaveContext.Errors.Count > 0)
                        {
                            return (saveContext, BuildValidationError(resourceSaveContext.Errors));
                        }

                        if (resourceSaveContext.IsHandled)
                        {
                            saveContext.Handled();
                        }
                    }

                    if (!saveContext.IsHandled)
                    {
                        var validationError = await ValidateEntityAsync(
                            saveContext.SavedEntity,
                            ResourceValidationOperation.Edit,
                            ct
                        );
                        if (validationError is not null)
                        {
                            return (saveContext, validationError);
                        }

                        await Db.SaveChangesAsync(ct);
                    }

                    return (saveContext, null);
                },
                cancellationToken
            );

            if (error is not null)
            {
                return new(null, error);
            }

            savedEntity = context!.SavedEntity;
        }
        catch (DbUpdateConcurrencyException)
        {
            Db.ChangeTracker.Clear();
            var existing = await GetAsync(key, cancellationToken);
            return existing.IsSuccess
                ? McpToolOutcome<McpMutationResult>.Fail(
                    "concurrency_conflict",
                    $"Record '{key}' on '{Slug}' changed concurrently. Reload it with get_record and try again."
                )
                : McpToolOutcome<McpMutationResult>.Fail(
                    "not_found",
                    $"No '{SingularLabel}' record was found with key '{key}'."
                );
        }
        catch (DbUpdateException exception)
        {
            Db.ChangeTracker.Clear();
            logger.LogWarning(
                exception,
                "The database refused to update {Entity} {Key}.",
                typeof(TEntity).Name,
                key
            );
            return McpToolOutcome<McpMutationResult>.Fail(
                "database_error",
                $"The database refused to update '{SingularLabel}' record '{key}'. A unique constraint or foreign key may have been violated."
            );
        }
        catch
        {
            Db.ChangeTracker.Clear();
            throw;
        }

        return await FinalizeUpdateAsync(
            savedEntity,
            key,
            resourceEvents,
            events,
            cancellationToken
        );
    }

    private async Task<McpToolOutcome<McpMutationResult>> FinalizeUpdateAsync(
        TEntity savedEntity,
        string key,
        EfCoreResourceEvents<TEntity>? resourceEvents,
        EfCoreEditEvents<TEntity, TEntity>? events,
        CancellationToken cancellationToken
    )
    {
        if (resourceEvents is { HasUpdated: true })
        {
            await RunPostSaveEventAsync(
                () =>
                    resourceEvents.UpdatedAsync(new(Db, savedEntity, services), cancellationToken),
                "updated",
                cancellationToken
            );
        }

        if (events is not null)
        {
            await RunPostSaveEventAsync(
                () =>
                    events.UpdatedAsync(
                        new(Db, savedEntity, savedEntity, services),
                        cancellationToken
                    ),
                "updated",
                cancellationToken
            );
        }

        var savedKey = GetKey(savedEntity) ?? key;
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
                FormatTitle(savedEntity),
                SerializeRecord(savedEntity, GetFields())
            )
        );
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

        if (!EfCoreResourceKey.TryCreatePredicate<TEntity>(Db, key, out var keyPredicate))
        {
            return McpToolOutcome<McpMutationResult>.Fail(
                "not_found",
                $"No '{SingularLabel}' record was found with key '{key}'."
            );
        }

        if (deleteOptions.RequireApproval || deleteOptions.ApprovalPredicate is not null)
        {
            var staged = await TryStageDeleteAsync(
                deleteOptions,
                key,
                keyPredicate,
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

        return await ExecuteDeleteDirectAsync(deleteOptions, key, keyPredicate, cancellationToken);
    }

    private async Task<McpToolOutcome<McpMutationResult>?> TryStageDeleteAsync(
        EfCoreMcpDeleteOptions<TEntity> deleteOptions,
        string key,
        Expression<Func<TEntity, bool>> keyPredicate,
        string? reason,
        ClaimsPrincipal user,
        string? clientName,
        string? reviewBaseUrl,
        CancellationToken cancellationToken
    )
    {
        var readFields = GetFields();
        var events = deleteOptions.Events;
        var resourceEvents = _efCoreOptions.Events.GetEvents(services);
        var hasResourceDeleting = resourceEvents is { HasDeleting: true };
        var keepTracked = false;

        try
        {
            IQueryable<TEntity> query = Db.Set<TEntity>();
            query = await _efCoreOptions.QueryAsync(
                Db,
                services,
                query,
                EfCoreQueryKind.Write,
                cancellationToken
            );
            query = ApplyIncludes(query, readFields);

            var entity = await query.FirstOrDefaultAsync(keyPredicate, cancellationToken);
            if (entity is null)
            {
                return McpToolOutcome<McpMutationResult>.Fail(
                    "not_found",
                    $"No '{SingularLabel}' record was found with key '{key}'."
                );
            }

            var approvalContext = new McpDeleteApprovalContext<TEntity>(user, entity, reason);
            var requiresApproval =
                deleteOptions.RequireApproval
                || (deleteOptions.ApprovalPredicate?.Invoke(approvalContext) ?? false);

            if (!requiresApproval)
            {
                if (events is null && !hasResourceDeleting)
                {
                    keepTracked = true;
                    return await SavePreparedDeleteAsync(
                        entity,
                        key,
                        resourceEvents,
                        cancellationToken
                    );
                }

                return null;
            }

            var diffs = new List<McpFieldDiff>(readFields.Count);
            var snapshot = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            foreach (var field in readFields)
            {
                var beforeDisplay = FormatReadFieldValue(entity, field, forDisplay: true);
                diffs.Add(new(field.JsonName, beforeDisplay, null, field.Label));
                snapshot[field.JsonName] = FormatReadFieldValue(entity, field, forDisplay: false);
            }

            var recordKey = GetKey(entity) ?? key;
            var recordTitle = FormatTitle(entity);
            var summary =
                deleteOptions.ApprovalSummary?.Invoke(approvalContext)
                ?? (
                    string.IsNullOrWhiteSpace(recordTitle)
                        ? $"Delete {SingularLabel} #{recordKey}"
                        : $"Delete {SingularLabel} #{recordKey} ({recordTitle})"
                );

            var changeRequest = CreatePendingChangeRequest(
                McpMutationOperation.Delete,
                recordKey,
                recordTitle,
                summary,
                reason,
                user,
                clientName,
                payloadJson: null,
                diffs,
                snapshot,
                deleteOptions.ApprovalExpiration
            );

            await approvalStore.AddAsync(changeRequest, cancellationToken);
            return BuildPendingOutcome(changeRequest, reviewBaseUrl);
        }
        finally
        {
            if (!keepTracked)
            {
                Db.ChangeTracker.Clear();
            }
        }
    }

    private async Task<McpToolOutcome<McpMutationResult>> SavePreparedDeleteAsync(
        TEntity entity,
        string key,
        EfCoreResourceEvents<TEntity>? resourceEvents,
        CancellationToken cancellationToken
    )
    {
        var deletedKey = GetKey(entity) ?? key;
        var deletedTitle = FormatTitle(entity);

        try
        {
            Db.Set<TEntity>().Remove(entity);
            await Db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            Db.ChangeTracker.Clear();
            var existing = await GetAsync(key, cancellationToken);
            return existing.IsSuccess
                ? McpToolOutcome<McpMutationResult>.Fail(
                    "concurrency_conflict",
                    $"Record '{key}' on '{Slug}' changed concurrently. Reload it with get_record and try again."
                )
                : McpToolOutcome<McpMutationResult>.Fail(
                    "not_found",
                    $"No '{SingularLabel}' record was found with key '{key}'."
                );
        }
        catch (DbUpdateException exception)
        {
            Db.ChangeTracker.Clear();
            logger.LogWarning(
                exception,
                "The database refused to delete {Entity} {Key}.",
                typeof(TEntity).Name,
                key
            );
            return McpToolOutcome<McpMutationResult>.Fail(
                "delete_blocked",
                $"Record '{key}' on '{Slug}' couldn't be deleted because other records still refer to it."
            );
        }
        catch
        {
            Db.ChangeTracker.Clear();
            throw;
        }

        return await FinalizeDeleteAsync(
            entity,
            deletedKey,
            deletedTitle,
            resourceEvents,
            events: null,
            cancellationToken
        );
    }

    private async Task<McpToolOutcome<McpMutationResult>> ExecuteDeleteDirectAsync(
        EfCoreMcpDeleteOptions<TEntity> deleteOptions,
        string key,
        Expression<Func<TEntity, bool>> keyPredicate,
        CancellationToken cancellationToken
    )
    {
        var events = deleteOptions.Events;
        var resourceEvents = _efCoreOptions.Events.GetEvents(services);
        var hasResourceDeleting = resourceEvents is { HasDeleting: true };
        TEntity deletedEntity;
        string deletedKey;
        string? deletedTitle;

        try
        {
            var (entityResult, error) = await ExecuteWriteAsync(
                events is not null || hasResourceDeleting,
                async ct =>
                {
                    IQueryable<TEntity> query = Db.Set<TEntity>();
                    query = await _efCoreOptions.QueryAsync(
                        Db,
                        services,
                        query,
                        EfCoreQueryKind.Write,
                        ct
                    );

                    var entity = await query.FirstOrDefaultAsync(keyPredicate, ct);
                    if (entity is null)
                    {
                        return (
                            (TEntity?)null,
                            new McpError(
                                "not_found",
                                $"No '{SingularLabel}' record was found with key '{key}'."
                            )
                        );
                    }

                    if (events is not null || hasResourceDeleting)
                    {
                        var deletingContext = new EfCoreDeletingContext<TEntity>(
                            Db,
                            entity,
                            services
                        );
                        if (events is not null)
                        {
                            await events.DeletingAsync(deletingContext, ct);
                            if (deletingContext.Errors.Count > 0)
                            {
                                return (entity, BuildValidationError(deletingContext.Errors));
                            }
                        }

                        if (hasResourceDeleting && !deletingContext.IsHandled)
                        {
                            await resourceEvents!.DeletingAsync(deletingContext, ct);
                            if (deletingContext.Errors.Count > 0)
                            {
                                return (entity, BuildValidationError(deletingContext.Errors));
                            }
                        }

                        if (!deletingContext.IsHandled)
                        {
                            Db.Set<TEntity>().Remove(entity);
                            await Db.SaveChangesAsync(ct);
                        }
                    }
                    else
                    {
                        Db.Set<TEntity>().Remove(entity);
                        await Db.SaveChangesAsync(ct);
                    }

                    return (entity, (McpError?)null);
                },
                cancellationToken
            );

            if (error is not null)
            {
                return new(null, error);
            }

            deletedEntity = entityResult!;
            deletedKey = GetKey(deletedEntity) ?? key;
            deletedTitle = FormatTitle(deletedEntity);
        }
        catch (DbUpdateConcurrencyException)
        {
            Db.ChangeTracker.Clear();
            var existing = await GetAsync(key, cancellationToken);
            return existing.IsSuccess
                ? McpToolOutcome<McpMutationResult>.Fail(
                    "concurrency_conflict",
                    $"Record '{key}' on '{Slug}' changed concurrently. Reload it with get_record and try again."
                )
                : McpToolOutcome<McpMutationResult>.Fail(
                    "not_found",
                    $"No '{SingularLabel}' record was found with key '{key}'."
                );
        }
        catch (DbUpdateException exception)
        {
            Db.ChangeTracker.Clear();
            logger.LogWarning(
                exception,
                "The database refused to delete {Entity} {Key}.",
                typeof(TEntity).Name,
                key
            );
            return McpToolOutcome<McpMutationResult>.Fail(
                "delete_blocked",
                $"Record '{key}' on '{Slug}' couldn't be deleted because other records still refer to it."
            );
        }
        catch
        {
            Db.ChangeTracker.Clear();
            throw;
        }

        return await FinalizeDeleteAsync(
            deletedEntity,
            deletedKey,
            deletedTitle,
            resourceEvents,
            events,
            cancellationToken
        );
    }

    private async Task<McpToolOutcome<McpMutationResult>> FinalizeDeleteAsync(
        TEntity deletedEntity,
        string deletedKey,
        string? deletedTitle,
        EfCoreResourceEvents<TEntity>? resourceEvents,
        EfCoreDeleteEvents<TEntity>? events,
        CancellationToken cancellationToken
    )
    {
        if (resourceEvents is { HasDeleted: true })
        {
            await RunPostSaveEventAsync(
                () =>
                    resourceEvents.DeletedAsync(
                        new(Db, deletedEntity, services),
                        cancellationToken
                    ),
                "deleted",
                cancellationToken
            );
        }

        if (events is not null)
        {
            await RunPostSaveEventAsync(
                () => events.DeletedAsync(new(Db, deletedEntity, services), cancellationToken),
                "deleted",
                cancellationToken
            );
        }

        return McpToolOutcome<McpMutationResult>.Ok(
            new(Slug, "deleted", deletedKey, deletedTitle, null)
        );
    }

    public async Task<McpToolOutcome<McpMutationResult>> ApplyApprovedAsync(
        McpChangeRequest request,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(request);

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
                        $"Creating '{Slug}' records is no longer enabled through MCP."
                    );
                }

                if (string.IsNullOrWhiteSpace(request.PayloadJson))
                {
                    return McpToolOutcome<McpMutationResult>.Fail(
                        "invalid_payload",
                        "The staged create request has no payload."
                    );
                }

                using var doc = JsonDocument.Parse(request.PayloadJson);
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
                        $"Updating '{Slug}' records is no longer enabled through MCP."
                    );
                }

                if (
                    string.IsNullOrWhiteSpace(request.RecordKey)
                    || !EfCoreResourceKey.TryCreatePredicate<TEntity>(
                        Db,
                        request.RecordKey,
                        out var keyPredicate
                    )
                )
                {
                    return McpToolOutcome<McpMutationResult>.Fail(
                        "not_found",
                        $"No '{SingularLabel}' record was found with key '{request.RecordKey}'."
                    );
                }

                if (string.IsNullOrWhiteSpace(request.PayloadJson))
                {
                    return McpToolOutcome<McpMutationResult>.Fail(
                        "invalid_payload",
                        "The staged update request has no payload."
                    );
                }

                using var doc = JsonDocument.Parse(request.PayloadJson);
                return await ExecuteUpdateDirectAsync(
                    editOptions,
                    request.RecordKey,
                    keyPredicate,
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
                        $"Deleting '{Slug}' records is no longer enabled through MCP."
                    );
                }

                if (
                    string.IsNullOrWhiteSpace(request.RecordKey)
                    || !EfCoreResourceKey.TryCreatePredicate<TEntity>(
                        Db,
                        request.RecordKey,
                        out var keyPredicate
                    )
                )
                {
                    return McpToolOutcome<McpMutationResult>.Fail(
                        "not_found",
                        $"No '{SingularLabel}' record was found with key '{request.RecordKey}'."
                    );
                }

                return await ExecuteDeleteDirectAsync(
                    deleteOptions,
                    request.RecordKey,
                    keyPredicate,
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
            return new(false, false, []);
        }

        if (
            !EfCoreResourceKey.TryCreatePredicate<TEntity>(
                Db,
                request.RecordKey,
                out var keyPredicate
            )
        )
        {
            return new(true, true, []);
        }

        IQueryable<TEntity> query = Db.Set<TEntity>().AsNoTracking();
        query = await _efCoreOptions.QueryAsync(
            Db,
            services,
            query,
            EfCoreQueryKind.Read,
            cancellationToken
        );

        if (request.Operation == McpMutationOperation.Update)
        {
            var writeFields = GetEditFields();
            query = IncludeWritableCollections(query, writeFields);

            var entity = await query.FirstOrDefaultAsync(keyPredicate, cancellationToken);
            if (entity is null)
            {
                return new(true, true, []);
            }

            var fieldsByName = writeFields.ToDictionary(
                f => f.JsonName,
                StringComparer.OrdinalIgnoreCase
            );
            var changed = new List<string>();
            foreach (var (fieldName, expected) in request.OriginalFieldSnapshot)
            {
                if (!fieldsByName.TryGetValue(fieldName, out var field))
                {
                    continue;
                }

                var current = FormatWriteFieldValue(entity, field, forDisplay: false);
                if (!string.Equals(current, expected, StringComparison.Ordinal))
                {
                    changed.Add(fieldName);
                }
            }

            return new(changed.Count > 0, false, changed);
        }
        else
        {
            var readFields = GetFields();
            query = ApplyIncludes(query, readFields);
            var entity = await query.FirstOrDefaultAsync(keyPredicate, cancellationToken);
            if (entity is null)
            {
                return new(true, true, []);
            }

            var fieldsByName = readFields.ToDictionary(
                f => f.JsonName,
                StringComparer.OrdinalIgnoreCase
            );
            var changed = new List<string>();
            foreach (var (fieldName, expected) in request.OriginalFieldSnapshot)
            {
                if (!fieldsByName.TryGetValue(fieldName, out var field))
                {
                    continue;
                }

                var current = FormatReadFieldValue(entity, field, forDisplay: false);
                if (!string.Equals(current, expected, StringComparison.Ordinal))
                {
                    changed.Add(fieldName);
                }
            }

            return new(changed.Count > 0, false, changed);
        }
    }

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

    private string? FormatWriteFieldValue(TEntity entity, ResolvedWriteField field, bool forDisplay)
    {
        var value = field.Getter(entity);
        var leaf = field.Properties[^1];
        if (value is null)
        {
            return forDisplay ? McpPropertyMetadata.FormatDisplayValue(null, leaf) : null;
        }

        if (field.TargetEntityType is not null && value is IEnumerable collection and not string)
        {
            return FormatRelatedCollection(collection, field.TargetEntityType);
        }

        return forDisplay
            ? McpPropertyMetadata.FormatDisplayValue(value, leaf)
            : McpPropertyMetadata.FormatCanonicalScalar(value);
    }

    private string? FormatReadFieldValue(
        TEntity entity,
        EfCoreMcpResolvedField field,
        bool forDisplay
    )
    {
        var value = field.Getter(entity);
        var leaf = field.Properties[^1];
        if (value is null)
        {
            return forDisplay ? McpPropertyMetadata.FormatDisplayValue(null, leaf) : null;
        }

        if (field.Kind == EfCoreMcpFieldKind.Reference)
        {
            var title = references.FormatTitle(value);
            return string.IsNullOrWhiteSpace(title) ? value.ToString() : title;
        }

        if (
            field.Kind == EfCoreMcpFieldKind.CollectionReference
            && value is IEnumerable collection and not string
        )
        {
            var items = new List<string>();
            foreach (var item in collection)
            {
                if (item is null)
                {
                    continue;
                }

                var title = references.FormatTitle(item);
                items.Add(
                    string.IsNullOrWhiteSpace(title) ? item.ToString() ?? string.Empty : title
                );
            }

            return items.Count == 0 ? "[]" : string.Join(", ", items);
        }

        return forDisplay
            ? McpPropertyMetadata.FormatDisplayValue(value, leaf)
            : McpPropertyMetadata.FormatCanonicalScalar(value);
    }

    private string FormatRelatedCollection(IEnumerable collection, IEntityType targetEntityType)
    {
        var items = new List<string>();
        foreach (var item in collection)
        {
            if (item is null)
            {
                continue;
            }

            var title = references.FormatTitle(item);
            var key = GetRelatedKey(item);
            if (!string.IsNullOrWhiteSpace(title) && !string.IsNullOrWhiteSpace(key))
            {
                items.Add($"{title} (#{key})");
            }
            else if (!string.IsNullOrWhiteSpace(title))
            {
                items.Add(title);
            }
            else if (!string.IsNullOrWhiteSpace(key))
            {
                items.Add($"#{key}");
            }
        }

        return items.Count == 0 ? "[]" : string.Join(", ", items);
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

    private async Task<(TState? State, McpError? Error)> ExecuteWriteAsync<TState>(
        bool useTransaction,
        Func<CancellationToken, Task<(TState? State, McpError? Error)>> operation,
        CancellationToken cancellationToken
    )
    {
        if (!useTransaction)
        {
            var (state, error) = await operation(cancellationToken);
            if (error is not null)
            {
                Db.ChangeTracker.Clear();
            }

            return (state, error);
        }

        var attempt = 0;
        return await Db
            .Database.CreateExecutionStrategy()
            .ExecuteAsync<(TState? State, McpError? Error)>(
                async ct =>
                {
                    if (attempt++ > 0)
                    {
                        Db.ChangeTracker.Clear();
                    }

                    await using var transaction =
                        Db.Database.CurrentTransaction is null
                        && Db.Database.ProviderName != InMemoryProviderName
                            ? await Db.Database.BeginTransactionAsync(ct)
                            : null;

                    var (state, error) = await operation(ct);
                    if (error is not null)
                    {
                        Db.ChangeTracker.Clear();
                        return (state, error);
                    }

                    if (transaction is not null)
                    {
                        await transaction.CommitAsync(ct);
                    }

                    return (state, null);
                },
                cancellationToken
            );
    }

    private async Task<McpError?> ValidateEntityAsync(
        TEntity entity,
        ResourceValidationOperation operation,
        CancellationToken cancellationToken
    )
    {
        var allErrors = EfCoreMcpWriteBinder.ValidateDataAnnotations(Db, entity, services);

        var validatorErrors = await resourceValidator.ValidateAsync(
            entity,
            operation,
            cancellationToken
        );

        foreach (var err in validatorErrors)
        {
            allErrors.Add(
                new(
                    string.IsNullOrWhiteSpace(err.FieldName) ? null : ToCamelPath(err.FieldName),
                    err.Message
                )
            );
        }

        return allErrors.Count > 0 ? BuildValidationError(allErrors) : null;
    }

    private static McpError BuildValidationError(IReadOnlyList<ResourceValidationError> errors) =>
        BuildValidationError(
            errors
                .Select(e => new McpValidationError(
                    string.IsNullOrWhiteSpace(e.FieldName) ? null : ToCamelPath(e.FieldName),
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

    private async Task RunPostSaveEventAsync(
        Func<Task> action,
        string operation,
        CancellationToken cancellationToken
    )
    {
        try
        {
            await action();
        }
        catch (Exception exception)
            when (exception is not OperationCanceledException
                || !cancellationToken.IsCancellationRequested
            )
        {
            logger.LogError(
                exception,
                "The MCP {Operation} event of {Entity} failed after the change was saved.",
                operation,
                typeof(TEntity).Name
            );
        }
    }

    private IReadOnlyList<ResolvedWriteField> GetCreateFields() =>
        metadata.GetCreateFields(Db.Model.FindEntityType(typeof(TEntity))!);

    private IReadOnlyList<ResolvedWriteField> GetEditFields() =>
        metadata.GetEditFields(Db.Model.FindEntityType(typeof(TEntity))!);

    private IQueryable<TEntity> ApplyIncludes(
        IQueryable<TEntity> query,
        IReadOnlyList<EfCoreMcpResolvedField> fields
    )
    {
        var entityType = Db.Model.FindEntityType(typeof(TEntity))!;
        var includes = new HashSet<string>(StringComparer.Ordinal);

        if (_resourceOptions.Title is { } titleExpression)
        {
            foreach (
                var path in EfCorePropertyPaths.FindDisplayIncludePaths(entityType, titleExpression)
            )
            {
                includes.Add(path);
            }
        }

        foreach (var field in fields)
        {
            if (field.Kind == EfCoreMcpFieldKind.Scalar)
            {
                continue;
            }

            if (
                EfCorePropertyPaths.FindDisplayIncludePath(entityType, field.Properties) is
                { } includePath
            )
            {
                includes.Add(includePath);
            }
        }

        var collectionIncludes = 0;
        foreach (var include in includes)
        {
            query = query.Include(include);
            if (ContainsCollectionNavigation(entityType, include))
            {
                collectionIncludes++;
            }
        }

        return ApplySplitQueryIfNeeded(query, collectionIncludes);
    }

    private IQueryable<TEntity> IncludeWritableCollections(
        IQueryable<TEntity> query,
        IReadOnlyList<ResolvedWriteField> writeFields
    )
    {
        var collectionIncludes = 0;
        foreach (var collectionField in writeFields)
        {
            if (collectionField.TargetEntityType is null)
            {
                continue;
            }

            query = query.Include(collectionField.PropertyPath);
            collectionIncludes++;
        }

        return ApplySplitQueryIfNeeded(query, collectionIncludes);
    }

    private IQueryable<TEntity> ApplySplitQueryIfNeeded(
        IQueryable<TEntity> query,
        int collectionIncludes
    )
    {
        if (
            collectionIncludes > 1
            && AsSplitQueryDelegate is not null
            && IsRelationalDatabase?.Invoke(Db.Database) == true
        )
        {
            query = AsSplitQueryDelegate(query);
        }

        return query;
    }

    private static bool ContainsCollectionNavigation(IEntityType entityType, string path)
    {
        var current = entityType;
        foreach (var segment in path.Split('.'))
        {
            var navigation =
                (INavigationBase?)current.FindNavigation(segment)
                ?? current.FindSkipNavigation(segment);
            if (navigation is null)
            {
                return false;
            }

            if (navigation.IsCollection)
            {
                return true;
            }

            current = navigation.TargetEntityType;
        }

        return false;
    }

    private static Func<IQueryable<TEntity>, IQueryable<TEntity>>? CreateAsSplitQuery() =>
        Type.GetType(
                "Microsoft.EntityFrameworkCore.RelationalQueryableExtensions, Microsoft.EntityFrameworkCore.Relational"
            )
            ?.GetMethod("AsSplitQuery", BindingFlags.Public | BindingFlags.Static)
            ?.MakeGenericMethod(typeof(TEntity))
            .CreateDelegate<Func<IQueryable<TEntity>, IQueryable<TEntity>>>();

    private static Func<DatabaseFacade, bool>? CreateIsRelational() =>
        Type.GetType(
                "Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions, Microsoft.EntityFrameworkCore.Relational"
            )
            ?.GetMethod("IsRelational", BindingFlags.Public | BindingFlags.Static)
            ?.CreateDelegate<Func<DatabaseFacade, bool>>();

    private JsonObject SerializeRecord(TEntity entity, IReadOnlyList<EfCoreMcpResolvedField> fields)
    {
        var obj = new JsonObject();

        var key = GetKey(entity);
        if (key is not null)
        {
            obj["key"] = key;
        }

        var title = FormatTitle(entity);
        if (title is not null)
        {
            obj["title"] = title;
        }

        foreach (var field in fields)
        {
            var rawValue = field.Getter(entity);
            obj[field.JsonName] = field.Kind switch
            {
                EfCoreMcpFieldKind.Scalar => SerializeScalar(rawValue),
                EfCoreMcpFieldKind.Reference => SerializeReference(rawValue),
                EfCoreMcpFieldKind.CollectionReference => SerializeCollectionReference(rawValue),
                _ => null,
            };
        }

        return obj;
    }

    private JsonNode? SerializeReference(object? value)
    {
        if (value is null)
        {
            return null;
        }

        var key = GetRelatedKey(value);
        var title = references.FormatTitle(value) ?? key;

        return new JsonObject { ["key"] = key, ["title"] = title };
    }

    private JsonNode SerializeCollectionReference(object? value)
    {
        var array = new JsonArray();
        if (value is IEnumerable items)
        {
            foreach (var item in items)
            {
                if (item is not null)
                {
                    array.Add(SerializeReference(item));
                }
            }
        }

        return array;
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

    private string? GetKey(TEntity entity)
    {
        if (_resourceOptions.KeySelector is { } selector)
        {
            return selector(entity);
        }

        return GetRelatedKey(entity);
    }

    private string? GetRelatedKey(object entity) =>
        EfCoreMcpKeyAccessor.GetKeyString(Db.Model, entity);

    private string? FormatTitle(TEntity entity) => metadata.FormatTitle(entity);

    private IReadOnlyList<EfCoreMcpResolvedField> GetFields() =>
        metadata.GetFields(Db.Model.FindEntityType(typeof(TEntity))!);

    private (
        IReadOnlyList<EfCoreMcpScope<TEntity>> Scopes,
        string? DefaultScope
    ) GetEffectiveScopes()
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
                .Items.Select(scope => new EfCoreMcpScope<TEntity>(
                    scope.Id,
                    scope.Title,
                    (scope as EfCoreResourceScopeOptions<TEntity>)?.Predicate,
                    scope.Description
                ))
                .ToArray();
            return (scopes, resourceScopes.DefaultScope);
        }

        return ([], null);
    }

    private EfCoreMcpSearch<TEntity>? GetEffectiveSearch()
    {
        if (_mcpOptions.SearchDisabled)
        {
            return null;
        }

        if (_mcpOptions.Search is { } mcpSearch)
        {
            return mcpSearch;
        }

        if (_resourceOptions.Search is EfCoreResourceSearchOptions<TEntity> resourceSearch)
        {
            return new(resourceSearch.Predicate, resourceSearch.Description);
        }

        return null;
    }

    private static string ToCamelPath(string path) =>
        string.Join(
            '.',
            path.Split('.').Select(segment => JsonNamingPolicy.CamelCase.ConvertName(segment))
        );
}
