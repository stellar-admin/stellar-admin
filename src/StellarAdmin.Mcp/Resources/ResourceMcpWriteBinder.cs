using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.Json;

namespace StellarAdmin.Mcp;

internal static class ResourceMcpWriteBinder
{
    internal static McpError? ApplyValues<TResource>(
        TResource resource,
        string resourceSlug,
        JsonElement values,
        IReadOnlyList<ResourceResolvedWriteField> allowedFields,
        ICollection<ResourceResolvedWriteField>? appliedFields = null
    )
        where TResource : class
    {
        if (
            !TryFlattenAndResolveFields(
                values,
                resourceSlug,
                allowedFields,
                out var resolvedEntries,
                out var error
            )
        )
        {
            return error;
        }

        foreach (var (field, rawValue) in resolvedEntries)
        {
            appliedFields?.Add(field);

            var scalarError = BindScalarField(resource, field, rawValue);
            if (scalarError is not null)
            {
                return scalarError;
            }
        }

        return null;
    }

    internal static bool TryFlattenAndResolveFields<TField>(
        JsonElement values,
        string resourceSlug,
        IReadOnlyList<TField> allowedFields,
        out List<(TField Field, JsonElement Value)> resolvedEntries,
        out McpError? error
    )
        where TField : IMcpWriteField
    {
        resolvedEntries = [];
        error = null;

        if (values.ValueKind != JsonValueKind.Object)
        {
            error = new(
                "invalid_values",
                "The 'values' argument must be a JSON object mapping field names to values.",
                $"Writable fields for '{resourceSlug}': {string.Join(", ", allowedFields.Select(f => f.JsonName))}."
            );
            return false;
        }

        var fieldsByName = allowedFields.ToDictionary(
            f => f.JsonName,
            StringComparer.OrdinalIgnoreCase
        );
        var nestedPrefixes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in allowedFields)
        {
            var dotIndex = field.JsonName.IndexOf('.');
            while (dotIndex > 0)
            {
                nestedPrefixes.Add(field.JsonName[..dotIndex]);
                dotIndex = field.JsonName.IndexOf('.', dotIndex + 1);
            }
        }

        var flattened = new List<(string Name, JsonElement Value)>();
        FlattenObject(values, prefix: null, fieldsByName, nestedPrefixes, flattened);

        var unknownFields = new List<string>();
        foreach (var (name, _) in flattened)
        {
            if (!fieldsByName.ContainsKey(name))
            {
                unknownFields.Add(name);
            }
        }

        if (unknownFields.Count > 0)
        {
            var allowedNames = allowedFields.Select(f => f.JsonName);
            error = new(
                "field_not_writable",
                $"Field(s) not writable on '{resourceSlug}': {string.Join(", ", unknownFields)}.",
                $"Writable fields for '{resourceSlug}': {string.Join(", ", allowedNames)}."
            );
            return false;
        }

        resolvedEntries = new List<(TField Field, JsonElement Value)>(flattened.Count);
        foreach (var (name, rawValue) in flattened)
        {
            resolvedEntries.Add((fieldsByName[name], rawValue));
        }

        return true;
    }

    internal static List<McpValidationError> ValidateDataAnnotations<TResource>(
        TResource resource,
        IReadOnlyList<ResourceResolvedWriteField> writeFields,
        IServiceProvider services
    )
        where TResource : class
    {
        var errors = new List<McpValidationError>();
        ValidateObject(resource, prefix: null, services, errors);

        var validatedNested = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in writeFields)
        {
            if (field.Properties.Length <= 1)
            {
                continue;
            }

            object? current = resource;
            var prefix = string.Empty;
            for (var i = 0; i < field.Properties.Length - 1; i++)
            {
                var segment = field.Properties[i];
                prefix = string.IsNullOrEmpty(prefix) ? segment.Name : $"{prefix}.{segment.Name}";
                current = segment.GetValue(current);
                if (current is null)
                {
                    break;
                }

                if (validatedNested.Add(prefix))
                {
                    ValidateObject(current, prefix, services, errors);
                }
            }
        }

        return errors;
    }

    internal static McpError? BindScalarField<TResource>(
        TResource resource,
        IMcpWriteField field,
        JsonElement rawValue
    )
        where TResource : class
    {
        var underlying = Nullable.GetUnderlyingType(field.ClrType) ?? field.ClrType;
        object? converted;

        if (rawValue.ValueKind == JsonValueKind.Null)
        {
            if (!field.IsNullable)
            {
                return new(
                    "invalid_field_value",
                    $"Field '{field.JsonName}' cannot be null.",
                    $"Expected a non-null {field.SchemaType} value."
                );
            }

            converted = null;
        }
        else if (
            !ResourceMcpValueConverter.TryConvertValue(
                rawValue,
                underlying,
                out converted,
                out var conversionError
            )
        )
        {
            var hint = field.EnumValues is { Count: > 0 }
                ? $"Valid values for '{field.JsonName}': {string.Join(", ", field.EnumValues)}."
                : $"Expected a {field.SchemaType} value.";
            return new(
                "invalid_field_value",
                $"Invalid value for field '{field.JsonName}': {conversionError}",
                hint
            );
        }

        object target = resource;
        for (var i = 0; i < field.Properties.Length - 1; i++)
        {
            var segment = field.Properties[i];
            var next = segment.GetValue(target);
            if (next is null)
            {
                next =
                    Activator.CreateInstance(segment.PropertyType)
                    ?? throw new InvalidOperationException(
                        $"Cannot instantiate nested type '{segment.PropertyType.Name}' for '{field.JsonName}'."
                    );
                segment.SetValue(target, next);
            }

            target = next;
        }

        field.Properties[^1].SetValue(target, converted);
        return null;
    }

    private static void FlattenObject<TField>(
        JsonElement obj,
        string? prefix,
        Dictionary<string, TField> fieldsByName,
        HashSet<string> nestedPrefixes,
        List<(string Name, JsonElement Value)> output
    )
    {
        foreach (var prop in obj.EnumerateObject())
        {
            var fullName = prefix is null ? prop.Name : $"{prefix}.{prop.Name}";
            if (
                prop.Value.ValueKind == JsonValueKind.Object
                && !fieldsByName.ContainsKey(fullName)
                && nestedPrefixes.Contains(fullName)
            )
            {
                FlattenObject(prop.Value, fullName, fieldsByName, nestedPrefixes, output);
            }
            else
            {
                output.Add((fullName, prop.Value));
            }
        }
    }

    internal static void ValidateObject(
        object instance,
        string? prefix,
        IServiceProvider services,
        List<McpValidationError> errors
    )
    {
        var results = new List<ValidationResult>();
        var context = new ValidationContext(instance, services, items: null);
        Validator.TryValidateObject(instance, context, results, validateAllProperties: true);

        foreach (var result in results)
        {
            var message = result.ErrorMessage ?? "Validation failed.";
            var memberNames = result.MemberNames.ToArray();
            if (memberNames.Length == 0)
            {
                errors.Add(
                    new(
                        prefix is null ? null : ResourceMcpValueConverter.ToCamelPath(prefix),
                        message
                    )
                );
            }
            else
            {
                foreach (var member in memberNames)
                {
                    var fullPath = prefix is null ? member : $"{prefix}.{member}";
                    errors.Add(new(ResourceMcpValueConverter.ToCamelPath(fullPath), message));
                }
            }
        }
    }
}

internal interface IMcpWriteField
{
    string JsonName { get; }

    PropertyInfo[] Properties { get; }

    Type ClrType { get; }

    string SchemaType { get; }

    bool IsNullable { get; }

    IReadOnlyList<string>? EnumValues { get; }
}

internal sealed record ResourceResolvedWriteField(
    string PropertyPath,
    string JsonName,
    string Label,
    PropertyInfo[] Properties,
    Type ClrType,
    string SchemaType,
    string? Format,
    bool IsNullable,
    bool IsRequired,
    string? Description,
    IReadOnlyList<string>? EnumValues,
    McpFieldConstraints? Constraints,
    Func<object, object?> Getter
) : IMcpWriteField;
