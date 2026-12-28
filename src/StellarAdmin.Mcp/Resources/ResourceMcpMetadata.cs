using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using System.Reflection;
using Microsoft.Extensions.Options;
using StellarAdmin.Resources;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Mcp;

internal sealed class ResourceMcpMetadata<TResource>
    where TResource : class
{
    private readonly Lazy<IReadOnlyList<ResourceResolvedWriteField>> _createFields;
    private readonly Lazy<IReadOnlyList<ResourceResolvedWriteField>> _editFields;
    private readonly Lazy<IReadOnlyList<ResourceMcpResolvedField>> _fields;
    private readonly ResourceMcpOptions<TResource> _mcpOptions;
    private readonly ResourceOptions<TResource> _resourceOptions;
    private readonly Lazy<Func<TResource, string?>?> _titleFormatter;

    public ResourceMcpMetadata(
        IOptions<ResourceOptions<TResource>> resourceOptions,
        IOptions<ResourceMcpOptions<TResource>> mcpOptions,
        ResourceRegistry resourceRegistry
    )
    {
        _resourceOptions = resourceOptions.Value;
        _mcpOptions = mcpOptions.Value;
        Slug =
            resourceRegistry.Find<TResource>()?.Slug ?? typeof(TResource).Name.ToLowerInvariant();

        _titleFormatter = new(() => _resourceOptions.Title?.Compile());
        _fields = new(BuildFields);
        _createFields = new(() =>
            _mcpOptions.Create is { } create
                ? ResolveWriteFields(create.Fields, isCreate: true)
                : []
        );
        _editFields = new(() =>
            _mcpOptions.Edit is { } edit ? ResolveWriteFields(edit.Fields, isCreate: false) : []
        );
    }

    public string Slug { get; }

    public IReadOnlyList<ResourceMcpResolvedField> Fields => _fields.Value;

    public IReadOnlyList<ResourceResolvedWriteField> CreateFields => _createFields.Value;

    public IReadOnlyList<ResourceResolvedWriteField> EditFields => _editFields.Value;

    public string? FormatTitle(TResource resource) => _titleFormatter.Value?.Invoke(resource);

    private IReadOnlyList<ResourceMcpResolvedField> BuildFields()
    {
        var result = new List<ResourceMcpResolvedField>();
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

        return result;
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

    private static ResourceMcpResolvedField CreateField(
        PropertyInfo[] properties,
        Action<McpFieldOptions>? configure
    )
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
            RootType: typeof(TResource),
            ClrType: clrType,
            SchemaType: schemaType,
            Format: McpPropertyMetadata.GetFormat(leaf),
            IsNullable: isNullable,
            Description: opts.Description ?? McpPropertyMetadata.GetDescription(leaf),
            EnumValues: enumValues,
            Filterable: opts.Filterable ?? false,
            AllowedOperators: allowedOperators,
            Sortable: opts.Sortable ?? false,
            Getter: ResourcePropertyPath.CompileGetter(typeof(TResource), properties)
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
            Constraints: McpPropertyMetadata.GetConstraints(leaf),
            Getter: ResourcePropertyPath.CompileGetter(typeof(TResource), properties)
        );
    }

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
}

internal sealed record ResourceMcpResolvedField(
    string PropertyPath,
    string JsonName,
    string Label,
    PropertyInfo[] Properties,
    Type RootType,
    Type ClrType,
    string SchemaType,
    string? Format,
    bool IsNullable,
    string? Description,
    IReadOnlyList<string>? EnumValues,
    bool Filterable,
    IReadOnlyList<ResourceFilterOperator> AllowedOperators,
    bool Sortable,
    Func<object, object?> Getter
)
{
    private LambdaExpression? _selector;

    public LambdaExpression Selector => _selector ??= BuildSelector();

    private LambdaExpression BuildSelector()
    {
        var parameter = Expression.Parameter(RootType, "resource");
        Expression body = parameter;
        foreach (var prop in Properties)
        {
            body = Expression.Property(body, prop);
        }

        return Expression.Lambda(body, parameter);
    }
}
