using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Options;
using StellarAdmin.Resources;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Mcp.EntityFrameworkCore;

internal sealed class EfCoreMcpMetadata<TEntity>
    where TEntity : class
{
    private readonly EfCoreResourceMcpOptions<TEntity> _mcpOptions;
    private readonly ConditionalWeakTable<IEntityType, ModelCache> _models = new();
    private readonly ResourceOptions<TEntity> _resourceOptions;
    private readonly ResourceRegistry _resourceRegistry;
    private readonly Lazy<Func<TEntity, string?>?> _titleFormatter;

    public EfCoreMcpMetadata(
        IOptions<ResourceOptions<TEntity>> resourceOptions,
        IOptions<EfCoreResourceMcpOptions<TEntity>> mcpOptions,
        ResourceRegistry resourceRegistry
    )
    {
        _resourceOptions = resourceOptions.Value;
        _mcpOptions = mcpOptions.Value;
        _resourceRegistry = resourceRegistry;
        Slug = resourceRegistry.Find<TEntity>()?.Slug ?? typeof(TEntity).Name.ToLowerInvariant();
        _titleFormatter = new(() => _resourceOptions.Title?.Compile());
    }

    public string Slug { get; }

    public string? FormatTitle(TEntity entity) => _titleFormatter.Value?.Invoke(entity);

    public IReadOnlyList<EfCoreMcpResolvedField> GetFields(IEntityType entityType) =>
        GetModelCache(entityType).Fields.Value;

    public IReadOnlyList<ResolvedWriteField> GetCreateFields(IEntityType entityType) =>
        GetModelCache(entityType).CreateFields.Value;

    public IReadOnlyList<ResolvedWriteField> GetEditFields(IEntityType entityType) =>
        GetModelCache(entityType).EditFields.Value;

    private ModelCache GetModelCache(IEntityType entityType) =>
        _models.GetValue(entityType, CreateModelCache);

    private ModelCache CreateModelCache(IEntityType entityType) =>
        new(
            new(() => BuildFields(entityType)),
            new(() =>
                _mcpOptions.Create is { } create
                    ? ResolveWriteFields(entityType, create.Fields, isCreate: true)
                    : []
            ),
            new(() =>
                _mcpOptions.Edit is { } edit
                    ? ResolveWriteFields(entityType, edit.Fields, isCreate: false)
                    : []
            )
        );

    private IReadOnlyList<EfCoreMcpResolvedField> BuildFields(IEntityType entityType)
    {
        var byPath = new Dictionary<string, EfCoreMcpResolvedField>(
            StringComparer.OrdinalIgnoreCase
        );
        var ordered = new List<EfCoreMcpResolvedField>();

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
                        existing.Kind == EfCoreMcpFieldKind.Scalar
                        && (opts.Filterable ?? existing.Filterable),
                    AllowedOperators =
                        existing.Kind == EfCoreMcpFieldKind.Scalar
                            ? opts.AllowedOperators is { Count: > 0 }
                                ? EfCoreMcpFilterBuilder.ResolveAllowedOperators(
                                    existing.ClrType,
                                    existing.IsNullable,
                                    opts.AllowedOperators
                                )
                                : existing.AllowedOperators
                            : [],
                    Sortable =
                        existing.Kind == EfCoreMcpFieldKind.Scalar
                        && (opts.Sortable ?? existing.Sortable),
                };

                var idx = ordered.IndexOf(existing);
                ordered[idx] = updated;
                byPath[path] = updated;
            }
        }

        return ordered;
    }

    private void CollectScalarProperties(
        IEntityType entityType,
        IReadOnlyList<PropertyInfo> prefix,
        Dictionary<string, EfCoreMcpResolvedField> byPath,
        List<EfCoreMcpResolvedField> ordered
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

    private EfCoreMcpResolvedField CreateField(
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
                    EfCoreMcpFieldKind.CollectionReference,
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
                    EfCoreMcpFieldKind.Reference,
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
                EfCoreMcpFieldKind.CollectionReference,
                isNullable: false,
                configure
            );
        }

        var efProp = current.FindProperty(leaf.Name);
        var isPropNullable =
            efProp?.IsNullable
            ?? (
                !leaf.PropertyType.IsValueType
                || Nullable.GetUnderlyingType(leaf.PropertyType) is not null
            );

        return CreateScalarField(properties, isPropNullable, configure);
    }

    private EfCoreMcpResolvedField CreateReferenceField(
        PropertyInfo[] properties,
        Type targetClrType,
        EfCoreMcpFieldKind kind,
        bool isNullable,
        Action<McpFieldOptions>? configure
    )
    {
        var opts = new McpFieldOptions();
        configure?.Invoke(opts);

        var targetSlug = _resourceRegistry.Find(targetClrType)?.Slug;

        var leaf = properties[^1];
        var path = ResourcePropertyPath.GetName(properties);
        return new(
            PropertyPath: path,
            JsonName: ToCamelPath(path),
            Label: McpPropertyMetadata.GetLabel(leaf),
            Properties: properties,
            RootType: typeof(TEntity),
            ClrType: leaf.PropertyType,
            Kind: kind,
            SchemaType: kind == EfCoreMcpFieldKind.CollectionReference
                ? "reference[]"
                : "reference",
            Format: McpPropertyMetadata.GetFormat(leaf),
            IsNullable: isNullable,
            Description: opts.Description ?? McpPropertyMetadata.GetDescription(leaf),
            EnumValues: null,
            ReferenceResourceSlug: targetSlug,
            Filterable: false,
            AllowedOperators: [],
            Sortable: false,
            Getter: ResourcePropertyPath.CompileGetter(typeof(TEntity), properties)
        );
    }

    private static EfCoreMcpResolvedField CreateScalarField(
        PropertyInfo[] properties,
        bool isNullable,
        Action<McpFieldOptions>? configure
    )
    {
        var opts = new McpFieldOptions();
        configure?.Invoke(opts);

        var leaf = properties[^1];
        var clrType = leaf.PropertyType;
        var underlying = Nullable.GetUnderlyingType(clrType) ?? clrType;
        var (schemaType, enumValues) = GetSchemaType(underlying);
        var path = ResourcePropertyPath.GetName(properties);

        return new(
            PropertyPath: path,
            JsonName: ToCamelPath(path),
            Label: McpPropertyMetadata.GetLabel(leaf),
            Properties: properties,
            RootType: typeof(TEntity),
            ClrType: clrType,
            Kind: EfCoreMcpFieldKind.Scalar,
            SchemaType: schemaType,
            Format: McpPropertyMetadata.GetFormat(leaf),
            IsNullable: isNullable,
            Description: opts.Description ?? McpPropertyMetadata.GetDescription(leaf),
            EnumValues: enumValues,
            ReferenceResourceSlug: null,
            Filterable: opts.Filterable ?? true,
            AllowedOperators: EfCoreMcpFilterBuilder.ResolveAllowedOperators(
                clrType,
                isNullable,
                opts.AllowedOperators
            ),
            Sortable: opts.Sortable ?? true,
            Getter: ResourcePropertyPath.CompileGetter(typeof(TEntity), properties)
        );
    }

    private IReadOnlyList<ResolvedWriteField> ResolveWriteFields(
        IEntityType entityType,
        EfCoreMcpWriteFieldSet fieldSet,
        bool isCreate
    )
    {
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

        var targetSlug = _resourceRegistry.Find(targetEntityType.ClrType)?.Slug;
        var leaf = properties[^1];
        var path = ResourcePropertyPath.GetName(properties);

        return new(
            PropertyPath: path,
            JsonName: ToCamelPath(path),
            Label: McpPropertyMetadata.GetLabel(leaf),
            Properties: properties,
            ClrType: leaf.PropertyType,
            SchemaType: "string[]",
            Format: McpPropertyMetadata.GetFormat(leaf),
            IsNullable: false,
            IsRequired: opts.Required ?? false,
            Description: opts.Description ?? McpPropertyMetadata.GetDescription(leaf),
            EnumValues: null,
            ReferenceResourceSlug: targetSlug,
            TargetEntityType: targetEntityType,
            Constraints: McpPropertyMetadata.GetConstraints(leaf),
            Getter: ResourcePropertyPath.CompileGetter(typeof(TEntity), properties)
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
                referenceSlug = _resourceRegistry.Find(fk.PrincipalEntityType.ClrType)?.Slug;
            }
        }

        return new(
            PropertyPath: path,
            JsonName: ToCamelPath(path),
            Label: McpPropertyMetadata.GetLabel(leaf),
            Properties: properties,
            ClrType: clrType,
            SchemaType: schemaType,
            Format: McpPropertyMetadata.GetFormat(leaf),
            IsNullable: isNullable,
            IsRequired: opts.Required ?? inferredRequired,
            Description: opts.Description ?? McpPropertyMetadata.GetDescription(leaf),
            EnumValues: enumValues,
            ReferenceResourceSlug: referenceSlug,
            TargetEntityType: null,
            Constraints: McpPropertyMetadata.GetConstraints(leaf),
            Getter: ResourcePropertyPath.CompileGetter(typeof(TEntity), properties)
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

    private static string ToCamelPath(string path) =>
        string.Join(
            '.',
            path.Split('.').Select(segment => JsonNamingPolicy.CamelCase.ConvertName(segment))
        );

    private sealed record ModelCache(
        Lazy<IReadOnlyList<EfCoreMcpResolvedField>> Fields,
        Lazy<IReadOnlyList<ResolvedWriteField>> CreateFields,
        Lazy<IReadOnlyList<ResolvedWriteField>> EditFields
    );
}

internal enum EfCoreMcpFieldKind
{
    Scalar,
    Reference,
    CollectionReference,
}

internal sealed record EfCoreMcpResolvedField(
    string PropertyPath,
    string JsonName,
    string Label,
    PropertyInfo[] Properties,
    Type RootType,
    Type ClrType,
    EfCoreMcpFieldKind Kind,
    string SchemaType,
    string? Format,
    bool IsNullable,
    string? Description,
    IReadOnlyList<string>? EnumValues,
    string? ReferenceResourceSlug,
    bool Filterable,
    IReadOnlyList<string> AllowedOperators,
    bool Sortable,
    Func<object, object?> Getter
)
{
    private LambdaExpression? _selector;

    public LambdaExpression Selector => _selector ??= BuildSelector();

    private LambdaExpression BuildSelector()
    {
        var parameter = Expression.Parameter(RootType, "entity");
        Expression body = parameter;
        foreach (var prop in Properties)
        {
            body = Expression.Property(body, prop);
        }

        return Expression.Lambda(body, parameter);
    }
}
