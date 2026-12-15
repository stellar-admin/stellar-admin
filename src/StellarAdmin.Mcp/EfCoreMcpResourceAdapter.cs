using System.Collections;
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
    IAuthorizationPolicyProvider policyProvider
) : IMcpResourceAdapter
    where TEntity : class
{
    private readonly StellarAdminOptions _adminOptions = adminOptions.Value;
    private readonly EfCoreResourceOptions<TEntity> _efCoreOptions = efCoreOptions.Value;
    private readonly StellarAdminMcpOptions _mcpGlobalOptions = mcpGlobalOptions.Value;
    private readonly EfCoreResourceMcpOptions<TEntity> _mcpOptions = mcpOptions.Value;
    private readonly ResourceOptions<TEntity> _resourceOptions = resourceOptions.Value;
    private readonly IReadOnlyList<ResourceRegistration> _registrations = [.. registrations];

    private DbContext? _db;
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

    public McpResourceDescription Describe()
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

        return new(
            Slug,
            SingularLabel,
            PluralLabel,
            Description,
            new(Read: true, Create: false, Update: false, Delete: false),
            scopes,
            search,
            defaultSort,
            DefaultPageSize,
            MaxPageSize,
            fieldDescriptions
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
