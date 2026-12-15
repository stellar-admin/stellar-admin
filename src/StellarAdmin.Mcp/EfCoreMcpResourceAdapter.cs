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
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StellarAdmin.EntityFrameworkCore;
using StellarAdmin.Resources;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Mcp;

internal sealed class EfCoreMcpResourceAdapter<TEntity>(
    IServiceProvider services,
    EfCoreContexts contexts,
    IOptions<StellarAdminOptions> adminOptions,
    IOptions<StellarAdminMcpOptions> mcpGlobalOptions,
    IOptions<ResourceOptions<TEntity>> resourceOptions,
    IOptions<EfCoreResourceOptions<TEntity>> efCoreOptions,
    IOptions<EfCoreResourceMcpOptions<TEntity>> mcpOptions,
    ResourceReferences references,
    IEnumerable<ResourceRegistration> registrations,
    IAuthorizationPolicyProvider policyProvider,
    ILogger<EfCoreMcpResourceAdapter<TEntity>> logger
) : IMcpResourceAdapter
    where TEntity : class
{
    private const string InMemoryProviderName = "Microsoft.EntityFrameworkCore.InMemory";

    private readonly StellarAdminOptions _adminOptions = adminOptions.Value;
    private readonly EfCoreResourceOptions<TEntity> _efCoreOptions = efCoreOptions.Value;
    private readonly StellarAdminMcpOptions _mcpGlobalOptions = mcpGlobalOptions.Value;
    private readonly EfCoreResourceMcpOptions<TEntity> _mcpOptions = mcpOptions.Value;
    private readonly ResourceOptions<TEntity> _resourceOptions = resourceOptions.Value;
    private readonly IReadOnlyList<ResourceRegistration> _registrations = [.. registrations];

    private IReadOnlyList<ResolvedWriteField>? _createFields;
    private DbContext? _db;
    private IReadOnlyList<ResolvedWriteField>? _editFields;
    private IReadOnlyList<ResolvedField>? _fields;
    private Func<TEntity, string?>? _titleFormatter;

    public string Slug =>
        field ??=
            _registrations
                .FirstOrDefault(r => r.ResourceType == typeof(TEntity))
                ?.ControllerName.ToLowerInvariant()
            ?? typeof(TEntity).Name.ToLowerInvariant();

    public string SingularLabel => _resourceOptions.SingularLabel;

    public string PluralLabel => _resourceOptions.PluralLabel;

    public string? Description => _mcpOptions.Description;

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
        metadata.AddRange(_adminOptions.AuthorizationMetadata);

        var registration = _registrations.FirstOrDefault(r => r.ResourceType == typeof(TEntity));
        if (registration is not null)
        {
            metadata.AddRange(registration.ResolveAuthorizationMetadata(services));
        }

        metadata.AddRange(_mcpOptions.AuthorizationMetadata);

        return await AuthorizeMetadataAsync(metadata, user, authorizationService);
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
            && await AuthorizeMetadataAsync(create.AuthorizationMetadata, user, authorizationService);

        var canUpdate =
            _mcpOptions.Edit is { } edit
            && await AuthorizeMetadataAsync(edit.AuthorizationMetadata, user, authorizationService);

        var canDelete =
            _mcpOptions.Delete is { } delete
            && await AuthorizeMetadataAsync(delete.AuthorizationMetadata, user, authorizationService);

        return new(Read: true, Create: canCreate, Update: canUpdate, Delete: canDelete);
    }

    public McpResourceDescription Describe(McpCapabilities capabilities)
    {
        var fields = GetFields();
        var scopes = _mcpOptions
            .Scopes.Select(s => new McpScopeDescription(
                s.Key,
                s.Label,
                s.Description,
                string.Equals(s.Key, _mcpOptions.DefaultScope, StringComparison.OrdinalIgnoreCase)
            ))
            .ToArray();

        var search = new McpSearchDescription(
            _mcpOptions.Search is not null,
            _mcpOptions.Search?.Description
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
                f.SchemaType,
                f.IsNullable,
                f.Description,
                f.EnumValues,
                f.ReferenceResourceSlug,
                f.Filterable,
                f.Filterable ? EfCoreMcpFilterBuilder.GetAllowedOperators(f.ClrType, f.IsNullable) : [],
                f.Sortable
            ))
            .ToArray();

        McpWriteOperationDescription? createDescription = null;
        if (capabilities.Create)
        {
            createDescription = new(
                GetCreateFields()
                    .Select(f => new McpWriteFieldDescription(
                        f.JsonName,
                        f.SchemaType,
                        f.IsNullable,
                        f.IsRequired,
                        f.Description,
                        f.EnumValues,
                        f.ReferenceResourceSlug
                    ))
                    .ToArray()
            );
        }

        McpWriteOperationDescription? updateDescription = null;
        if (capabilities.Update)
        {
            updateDescription = new(
                GetEditFields()
                    .Select(f => new McpWriteFieldDescription(
                        f.JsonName,
                        f.SchemaType,
                        f.IsNullable,
                        f.IsRequired,
                        f.Description,
                        f.EnumValues,
                        f.ReferenceResourceSlug
                    ))
                    .ToArray()
            );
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
            updateDescription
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
        IReadOnlyList<ResolvedField> projectedFields = fields;
        if (request.Fields is { Count: > 0 })
        {
            var selected = new List<ResolvedField>();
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
        string? appliedScopeKey = null;
        if (!string.IsNullOrWhiteSpace(request.Scope))
        {
            var scope = _mcpOptions.Scopes.FirstOrDefault(s =>
                string.Equals(s.Key, request.Scope, StringComparison.OrdinalIgnoreCase)
            );
            if (scope is null)
            {
                var hint =
                    _mcpOptions.Scopes.Count > 0
                        ? $"Available scopes for '{Slug}': {string.Join(", ", _mcpOptions.Scopes.Select(s => s.Key))}."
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
        else if (!string.IsNullOrWhiteSpace(_mcpOptions.DefaultScope))
        {
            var defaultScope = _mcpOptions.Scopes.FirstOrDefault(s =>
                string.Equals(s.Key, _mcpOptions.DefaultScope, StringComparison.OrdinalIgnoreCase)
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
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            if (_mcpOptions.Search is null)
            {
                return McpToolOutcome<McpListResult>.Fail(
                    "search_not_enabled",
                    $"Free-text search is not enabled on resource '{Slug}'.",
                    "Use the 'filters' parameter with filterable fields instead, or call describe_resource to inspect available filters."
                );
            }

            query = query.Where(_mcpOptions.Search.Predicate(request.Search.Trim()));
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
                    field.IsNullable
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

        var totalCount = await query.LongCountAsync(cancellationToken);

        // Sort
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

            var direction =
                directionText == "desc"
                    ? ResourceSortDirection.Descending
                    : ResourceSortDirection.Ascending;

            query = EfCoreOrdering.Order(query, sortField.BuildSelector(), direction);
        }
        else if (_mcpOptions.DefaultSort is { } defaultSort)
        {
            query = EfCoreOrdering.Order(query, defaultSort.Selector, defaultSort.Direction);
        }

        // Includes for projected references and title expression
        query = ApplyIncludes(query, projectedFields);

        // Paging
        var page = Math.Max(1, request.Page ?? 1);
        var pageSize = Math.Clamp(request.PageSize ?? DefaultPageSize, 1, MaxPageSize);
        var skip = (page - 1) * pageSize;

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

        var writeFields = GetCreateFields();
        var events = createOptions.Events;

        TEntity savedEntity;
        try
        {
            var (context, error) = await ExecuteWriteAsync(
                events is not null,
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
            logger.LogWarning(exception, "The database refused to create {Entity}.", typeof(TEntity).Name);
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

        var writeFields = GetEditFields();
        var events = editOptions.Events;

        TEntity savedEntity;
        try
        {
            var (context, error) = await ExecuteWriteAsync(
                events is not null,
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

                    foreach (var collectionField in writeFields.Where(f => f.TargetEntityType is not null))
                    {
                        query = query.Include(collectionField.PropertyPath);
                    }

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

        var events = deleteOptions.Events;
        TEntity deletedEntity;
        string deletedKey;
        string? deletedTitle;

        try
        {
            var (entityResult, error) = await ExecuteWriteAsync(
                events is not null,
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

                    if (events is not null)
                    {
                        var deletingContext = new EfCoreDeletingContext<TEntity>(
                            Db,
                            entity,
                            services
                        );
                        await events.DeletingAsync(deletingContext, ct);
                        if (deletingContext.Errors.Count > 0)
                        {
                            return (entity, BuildValidationError(deletingContext.Errors));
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

        var validatorErrors = await ResourceValidatorRunner.ValidateAsync<TEntity, TEntity>(
            services,
            entity,
            entity,
            operation,
            _resourceOptions.ValidatorTypes,
            [],
            null,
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
        _createFields ??= ResolveWriteFields(_mcpOptions.Create!.Fields, isCreate: true);

    private IReadOnlyList<ResolvedWriteField> GetEditFields() =>
        _editFields ??= ResolveWriteFields(_mcpOptions.Edit!.Fields, isCreate: false);

    private IReadOnlyList<ResolvedWriteField> ResolveWriteFields(
        EfCoreMcpWriteFieldSet fieldSet,
        bool isCreate
    )
    {
        var entityType = Db.Model.FindEntityType(typeof(TEntity))!;
        var byPath = new Dictionary<string, ResolvedWriteField>(StringComparer.OrdinalIgnoreCase);
        var ordered = new List<ResolvedWriteField>();

        if (fieldSet.IncludeAllScalarFields)
        {
            CollectWritableScalarProperties(entityType, [], fieldSet, isCreate, byPath, ordered);
        }

        foreach (var explicitField in fieldSet.ExplicitFields)
        {
            var props = ResourcePropertyPath.GetProperties(explicitField.Selector);
            if (props is null || props.Length == 0)
            {
                continue;
            }

            var path = ResourcePropertyPath.GetName(props);
            var resolved = CreateWriteField(entityType, props, isCreate, explicitField.Configure);
            if (byPath.TryGetValue(path, out var existing))
            {
                var idx = ordered.IndexOf(existing);
                ordered[idx] = resolved;
                byPath[path] = resolved;
            }
            else
            {
                byPath[path] = resolved;
                ordered.Add(resolved);
            }
        }

        foreach (var (path, actions) in fieldSet.FieldConfigurations)
        {
            if (byPath.TryGetValue(path, out var existing))
            {
                var opts = new McpWriteFieldOptions
                {
                    Description = existing.Description,
                    Required = existing.IsRequired,
                };
                foreach (var action in actions)
                {
                    action(opts);
                }

                var updated = existing with
                {
                    Description = opts.Description,
                    IsRequired = opts.Required ?? existing.IsRequired,
                };
                var idx = ordered.IndexOf(existing);
                ordered[idx] = updated;
                byPath[path] = updated;
            }
        }

        return ordered;
    }

    private void CollectWritableScalarProperties(
        IEntityType entityType,
        IReadOnlyList<PropertyInfo> prefix,
        EfCoreMcpWriteFieldSet fieldSet,
        bool isCreate,
        Dictionary<string, ResolvedWriteField> byPath,
        List<ResolvedWriteField> ordered
    )
    {
        foreach (var property in entityType.GetProperties())
        {
            if (property.PropertyInfo is not { } clrProp)
            {
                continue;
            }

            if (
                clrProp.PropertyType == typeof(byte[])
                || property.IsPrimaryKey()
                || property.ValueGenerated != ValueGenerated.Never
            )
            {
                continue;
            }

            PropertyInfo[] fullPath = [.. prefix, clrProp];
            var pathName = ResourcePropertyPath.GetName(fullPath);

            if (fieldSet.ExcludedPaths.Contains(pathName) || byPath.ContainsKey(pathName))
            {
                continue;
            }

            var resolved = CreateScalarWriteField(entityType, fullPath, property, isCreate, null);
            byPath[pathName] = resolved;
            ordered.Add(resolved);
        }

        foreach (var navigation in entityType.GetNavigations())
        {
            if (
                !navigation.TargetEntityType.IsOwned()
                || navigation.IsCollection
                || navigation.PropertyInfo is not { } navProp
            )
            {
                continue;
            }

            PropertyInfo[] nextPrefix = [.. prefix, navProp];
            var prefixPath = ResourcePropertyPath.GetName(nextPrefix);
            if (fieldSet.ExcludedPaths.Contains(prefixPath))
            {
                continue;
            }

            CollectWritableScalarProperties(
                navigation.TargetEntityType,
                nextPrefix,
                fieldSet,
                isCreate,
                byPath,
                ordered
            );
        }
    }

    private ResolvedWriteField CreateWriteField(
        IEntityType rootEntityType,
        PropertyInfo[] properties,
        bool isCreate,
        Action<McpWriteFieldOptions>? configure
    )
    {
        var current = rootEntityType;
        for (var i = 0; i < properties.Length - 1; i++)
        {
            var nav = current.FindNavigation(properties[i].Name);
            if (nav is null)
            {
                break;
            }

            current = nav.TargetEntityType;
        }

        var leaf = properties[^1];
        var skipNav = current.FindSkipNavigation(leaf.Name);
        if (skipNav is not null)
        {
            return CreateCollectionWriteField(properties, skipNav.TargetEntityType, configure);
        }

        var leafNav = current.FindNavigation(leaf.Name);
        if (leafNav is { IsCollection: true })
        {
            return CreateCollectionWriteField(properties, leafNav.TargetEntityType, configure);
        }

        var efProp = current.FindProperty(leaf.Name);
        return CreateScalarWriteField(current, properties, efProp, isCreate, configure);
    }

    private ResolvedWriteField CreateCollectionWriteField(
        PropertyInfo[] properties,
        IEntityType targetEntityType,
        Action<McpWriteFieldOptions>? configure
    )
    {
        var opts = new McpWriteFieldOptions();
        configure?.Invoke(opts);

        var targetSlug = _registrations
            .FirstOrDefault(r => r.ResourceType == targetEntityType.ClrType)
            ?.ControllerName.ToLowerInvariant();
        var path = ResourcePropertyPath.GetName(properties);

        return new(
            PropertyPath: path,
            JsonName: ToCamelPath(path),
            Properties: properties,
            ClrType: properties[^1].PropertyType,
            SchemaType: "string[]",
            IsNullable: false,
            IsRequired: opts.Required ?? false,
            Description: opts.Description,
            EnumValues: null,
            ReferenceResourceSlug: targetSlug,
            TargetEntityType: targetEntityType
        );
    }

    private ResolvedWriteField CreateScalarWriteField(
        IEntityType declaringEntityType,
        PropertyInfo[] properties,
        IProperty? efProp,
        bool isCreate,
        Action<McpWriteFieldOptions>? configure
    )
    {
        var opts = new McpWriteFieldOptions();
        configure?.Invoke(opts);

        var leaf = properties[^1];
        var clrType = leaf.PropertyType;
        var underlying = Nullable.GetUnderlyingType(clrType) ?? clrType;
        var isNullable =
            efProp?.IsNullable
            ?? (!clrType.IsValueType || Nullable.GetUnderlyingType(clrType) is not null);
        var (schemaType, enumValues) = GetSchemaType(underlying);
        var path = ResourcePropertyPath.GetName(properties);

        var inferredRequired = false;
        if (isCreate)
        {
            var hasRequiredAttr = leaf.GetCustomAttribute<RequiredAttribute>() is not null;
            var isNonNullableStringWithoutDefault =
                clrType == typeof(string)
                && !isNullable
                && (
                    efProp is null
                    || (
                        efProp.FindAnnotation("Relational:DefaultValue") is null
                        && efProp.FindAnnotation("Relational:DefaultValueSql") is null
                    )
                );
            inferredRequired = hasRequiredAttr || isNonNullableStringWithoutDefault;
        }

        string? referenceSlug = null;
        if (efProp is not null)
        {
            var fk = declaringEntityType
                .GetForeignKeys()
                .FirstOrDefault(f => f.Properties.Count == 1 && f.Properties[0] == efProp);
            if (fk is not null)
            {
                referenceSlug = _registrations
                    .FirstOrDefault(r => r.ResourceType == fk.PrincipalEntityType.ClrType)
                    ?.ControllerName.ToLowerInvariant();
            }
        }

        return new(
            PropertyPath: path,
            JsonName: ToCamelPath(path),
            Properties: properties,
            ClrType: clrType,
            SchemaType: schemaType,
            IsNullable: isNullable,
            IsRequired: opts.Required ?? inferredRequired,
            Description: opts.Description,
            EnumValues: enumValues,
            ReferenceResourceSlug: referenceSlug,
            TargetEntityType: null
        );
    }

    private IQueryable<TEntity> ApplyIncludes(
        IQueryable<TEntity> query,
        IReadOnlyList<ResolvedField> fields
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
            if (field.Kind == FieldKind.Scalar)
            {
                continue;
            }

            if (
                EfCorePropertyPaths.FindDisplayIncludePath(entityType, field.Properties)
                is { } includePath
            )
            {
                includes.Add(includePath);
            }
        }

        foreach (var include in includes)
        {
            query = query.Include(include);
        }

        return query;
    }

    private JsonObject SerializeRecord(TEntity entity, IReadOnlyList<ResolvedField> fields)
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
            var rawValue = ResourcePropertyPath.GetValue(entity, field.Properties);
            obj[field.JsonName] = field.Kind switch
            {
                FieldKind.Scalar => SerializeScalar(rawValue),
                FieldKind.Reference => SerializeReference(rawValue),
                FieldKind.CollectionReference => SerializeCollectionReference(rawValue),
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

    private string? GetRelatedKey(object entity)
    {
        var entityType = Db.Model.FindEntityType(entity.GetType());
        var pkProperty = entityType?.FindPrimaryKey()?.Properties.FirstOrDefault()?.PropertyInfo;
        var value = pkProperty?.GetValue(entity);

        return value is null ? null : Convert.ToString(value, CultureInfo.InvariantCulture);
    }

    private string? FormatTitle(TEntity entity)
    {
        if (_titleFormatter is null && _resourceOptions.Title is { } expr)
        {
            _titleFormatter = expr.Compile();
        }

        return _titleFormatter?.Invoke(entity);
    }

    private IReadOnlyList<ResolvedField> GetFields()
    {
        if (_fields is not null)
        {
            return _fields;
        }

        var entityType = Db.Model.FindEntityType(typeof(TEntity))!;
        var byPath = new Dictionary<string, ResolvedField>(StringComparer.OrdinalIgnoreCase);
        var ordered = new List<ResolvedField>();

        if (_mcpOptions.IncludeAllScalarFields)
        {
            CollectScalarProperties(entityType, [], byPath, ordered);
        }

        foreach (var explicitField in _mcpOptions.ExplicitFields)
        {
            var props = ResourcePropertyPath.GetProperties(explicitField.Selector);
            if (props is null || props.Length == 0)
            {
                continue;
            }

            var path = ResourcePropertyPath.GetName(props);
            var resolved = CreateField(entityType, props, explicitField.Configure);

            if (byPath.TryGetValue(path, out var existing))
            {
                var idx = ordered.IndexOf(existing);
                ordered[idx] = resolved;
                byPath[path] = resolved;
            }
            else
            {
                byPath[path] = resolved;
                ordered.Add(resolved);
            }
        }

        foreach (var (path, actions) in _mcpOptions.FieldConfigurations)
        {
            if (byPath.TryGetValue(path, out var existing))
            {
                var opts = new McpFieldOptions
                {
                    Description = existing.Description,
                    Filterable = existing.Filterable,
                    Sortable = existing.Sortable,
                };
                foreach (var action in actions)
                {
                    action(opts);
                }

                var updated = existing with
                {
                    Description = opts.Description,
                    Filterable =
                        existing.Kind == FieldKind.Scalar && (opts.Filterable ?? existing.Filterable),
                    Sortable =
                        existing.Kind == FieldKind.Scalar && (opts.Sortable ?? existing.Sortable),
                };

                var idx = ordered.IndexOf(existing);
                ordered[idx] = updated;
                byPath[path] = updated;
            }
        }

        _fields = ordered;
        return _fields;
    }

    private void CollectScalarProperties(
        IEntityType entityType,
        IReadOnlyList<PropertyInfo> prefix,
        Dictionary<string, ResolvedField> byPath,
        List<ResolvedField> ordered
    )
    {
        foreach (var property in entityType.GetProperties())
        {
            if (property.PropertyInfo is not { } clrProp)
            {
                continue;
            }

            // Skip binary blobs by default
            if (clrProp.PropertyType == typeof(byte[]))
            {
                continue;
            }

            PropertyInfo[] fullPath = [.. prefix, clrProp];
            var pathName = ResourcePropertyPath.GetName(fullPath);

            if (_mcpOptions.ExcludedPaths.Contains(pathName))
            {
                continue;
            }

            if (byPath.ContainsKey(pathName))
            {
                continue;
            }

            var resolved = CreateScalarField(fullPath, property.IsNullable, null);
            byPath[pathName] = resolved;
            ordered.Add(resolved);
        }

        foreach (var navigation in entityType.GetNavigations())
        {
            if (
                !navigation.TargetEntityType.IsOwned()
                || navigation.IsCollection
                || navigation.PropertyInfo is not { } navProp
            )
            {
                continue;
            }

            PropertyInfo[] nextPrefix = [.. prefix, navProp];
            var prefixPath = ResourcePropertyPath.GetName(nextPrefix);
            if (_mcpOptions.ExcludedPaths.Contains(prefixPath))
            {
                continue;
            }

            CollectScalarProperties(navigation.TargetEntityType, nextPrefix, byPath, ordered);
        }
    }

    private ResolvedField CreateField(
        IEntityType rootEntityType,
        PropertyInfo[] properties,
        Action<McpFieldOptions>? configure
    )
    {
        var current = rootEntityType;
        for (var i = 0; i < properties.Length - 1; i++)
        {
            var nav = current.FindNavigation(properties[i].Name);
            if (nav is null)
            {
                break;
            }

            current = nav.TargetEntityType;
        }

        var leaf = properties[^1];
        if (current.FindNavigation(leaf.Name) is { } leafNav)
        {
            if (leafNav.IsCollection)
            {
                return CreateReferenceField(
                    properties,
                    leafNav.TargetEntityType.ClrType,
                    FieldKind.CollectionReference,
                    isNullable: false,
                    configure
                );
            }

            if (!leafNav.TargetEntityType.IsOwned())
            {
                var isNullable = !leafNav.ForeignKey.IsRequired;
                return CreateReferenceField(
                    properties,
                    leafNav.TargetEntityType.ClrType,
                    FieldKind.Reference,
                    isNullable,
                    configure
                );
            }
        }

        if (current.FindSkipNavigation(leaf.Name) is { } skipNav)
        {
            return CreateReferenceField(
                properties,
                skipNav.TargetEntityType.ClrType,
                FieldKind.CollectionReference,
                isNullable: false,
                configure
            );
        }

        var efProp = current.FindProperty(leaf.Name);
        var isPropNullable =
            efProp?.IsNullable
            ?? (!leaf.PropertyType.IsValueType || Nullable.GetUnderlyingType(leaf.PropertyType) is not null);

        return CreateScalarField(properties, isPropNullable, configure);
    }

    private ResolvedField CreateReferenceField(
        PropertyInfo[] properties,
        Type targetClrType,
        FieldKind kind,
        bool isNullable,
        Action<McpFieldOptions>? configure
    )
    {
        var opts = new McpFieldOptions();
        configure?.Invoke(opts);

        var targetSlug = _registrations
            .FirstOrDefault(r => r.ResourceType == targetClrType)
            ?.ControllerName.ToLowerInvariant();

        var path = ResourcePropertyPath.GetName(properties);
        return new(
            PropertyPath: path,
            JsonName: ToCamelPath(path),
            Properties: properties,
            ClrType: properties[^1].PropertyType,
            Kind: kind,
            SchemaType: kind == FieldKind.CollectionReference ? "reference[]" : "reference",
            IsNullable: isNullable,
            Description: opts.Description,
            EnumValues: null,
            ReferenceResourceSlug: targetSlug,
            Filterable: false,
            Sortable: false
        );
    }

    private ResolvedField CreateScalarField(
        PropertyInfo[] properties,
        bool isNullable,
        Action<McpFieldOptions>? configure
    )
    {
        var opts = new McpFieldOptions();
        configure?.Invoke(opts);

        var clrType = properties[^1].PropertyType;
        var underlying = Nullable.GetUnderlyingType(clrType) ?? clrType;
        var (schemaType, enumValues) = GetSchemaType(underlying);
        var path = ResourcePropertyPath.GetName(properties);

        return new(
            PropertyPath: path,
            JsonName: ToCamelPath(path),
            Properties: properties,
            ClrType: clrType,
            Kind: FieldKind.Scalar,
            SchemaType: schemaType,
            IsNullable: isNullable,
            Description: opts.Description,
            EnumValues: enumValues,
            ReferenceResourceSlug: null,
            Filterable: opts.Filterable ?? true,
            Sortable: opts.Sortable ?? true
        );
    }

    private static (string SchemaType, IReadOnlyList<string>? EnumValues) GetSchemaType(Type type)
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

        if (type == typeof(int) || type == typeof(long) || type == typeof(short) || type == typeof(byte))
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

    private static string ToCamelPath(string path) =>
        string.Join(
            '.',
            path.Split('.').Select(segment => JsonNamingPolicy.CamelCase.ConvertName(segment))
        );

    private enum FieldKind
    {
        Scalar,
        Reference,
        CollectionReference,
    }

    private sealed record ResolvedField(
        string PropertyPath,
        string JsonName,
        PropertyInfo[] Properties,
        Type ClrType,
        FieldKind Kind,
        string SchemaType,
        bool IsNullable,
        string? Description,
        IReadOnlyList<string>? EnumValues,
        string? ReferenceResourceSlug,
        bool Filterable,
        bool Sortable
    )
    {
        public LambdaExpression BuildSelector()
        {
            var parameter = Expression.Parameter(typeof(TEntity), "entity");
            Expression body = parameter;
            foreach (var prop in Properties)
            {
                body = Expression.Property(body, prop);
            }

            return Expression.Lambda(body, parameter);
        }
    }
}
