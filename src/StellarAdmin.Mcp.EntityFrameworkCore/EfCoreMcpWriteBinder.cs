using System.Collections;
using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using StellarAdmin.EntityFrameworkCore;

namespace StellarAdmin.Mcp.EntityFrameworkCore;

internal static class EfCoreMcpWriteBinder
{
    private static readonly MethodInfo LoadRelatedMethod = typeof(EfCoreMcpWriteBinder).GetMethod(
        nameof(LoadRelatedEntitiesAsync),
        BindingFlags.NonPublic | BindingFlags.Static
    )!;

    private static readonly ConcurrentDictionary<
        Type,
        Func<
            DbContext,
            IReadOnlyList<string>,
            CancellationToken,
            Task<(List<object> Entities, List<string> MissingKeys)>
        >
    > RelatedEntityLoaders = new();

    internal static async Task<McpError?> ApplyValuesAsync<TEntity>(
        DbContext db,
        TEntity entity,
        string resourceSlug,
        JsonElement values,
        IReadOnlyList<ResolvedWriteField> allowedFields,
        CancellationToken cancellationToken,
        ICollection<ResolvedWriteField>? appliedFields = null
    )
        where TEntity : class
    {
        if (
            !ResourceMcpWriteBinder.TryFlattenAndResolveFields(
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

            if (field.TargetEntityType is not null)
            {
                var collectionError = await BindCollectionReferenceAsync(
                    db,
                    entity,
                    field,
                    rawValue,
                    cancellationToken
                );
                if (collectionError is not null)
                {
                    return collectionError;
                }

                continue;
            }

            var scalarError = ResourceMcpWriteBinder.BindScalarField(entity, field, rawValue);
            if (scalarError is not null)
            {
                return scalarError;
            }
        }

        return null;
    }

    internal static List<McpValidationError> ValidateDataAnnotations<TEntity>(
        DbContext db,
        TEntity entity,
        IServiceProvider services
    )
        where TEntity : class
    {
        var errors = new List<McpValidationError>();
        var entityType = db.Model.FindEntityType(typeof(TEntity));
        ValidateObjectRecursive(entity, entityType, prefix: null, services, errors);

        return errors;
    }

    private static async Task<McpError?> BindCollectionReferenceAsync<TEntity>(
        DbContext db,
        TEntity entity,
        ResolvedWriteField field,
        JsonElement rawValue,
        CancellationToken cancellationToken
    )
        where TEntity : class
    {
        if (rawValue.ValueKind != JsonValueKind.Array)
        {
            return new(
                "invalid_field_value",
                $"Field '{field.JsonName}' expects an array of related record keys.",
                field.ReferenceResourceSlug is { } slug
                    ? $"Pass an array of '{slug}' keys from list_records."
                    : "Pass an array of string keys."
            );
        }

        var keys = new List<string>();
        foreach (var item in rawValue.EnumerateArray())
        {
            var key = item.ValueKind switch
            {
                JsonValueKind.String => item.GetString(),
                JsonValueKind.Number => item.GetRawText(),
                _ => null,
            };

            if (string.IsNullOrWhiteSpace(key))
            {
                return new(
                    "invalid_field_value",
                    $"Field '{field.JsonName}' contains an invalid key entry.",
                    "Each entry must be a non-empty string or numeric key."
                );
            }

            if (!keys.Contains(key, StringComparer.OrdinalIgnoreCase))
            {
                keys.Add(key);
            }
        }

        var targetClrType = field.TargetEntityType!.ClrType;
        var loader = RelatedEntityLoaders.GetOrAdd(targetClrType, CreateRelatedEntityLoader);
        var (relatedEntities, missingKeys) = await loader(db, keys, cancellationToken);

        if (missingKeys.Count > 0)
        {
            return new(
                "invalid_reference",
                $"Unknown related key(s) for '{field.JsonName}': {string.Join(", ", missingKeys)}.",
                field.ReferenceResourceSlug is { } slug
                    ? $"Call list_records on '{slug}' to inspect valid keys."
                    : null
            );
        }

        var navProp = field.Properties[^1];
        var collection = navProp.GetValue(entity);
        if (collection is null)
        {
            var listType = typeof(List<>).MakeGenericType(targetClrType);
            collection = Activator.CreateInstance(listType)!;
            navProp.SetValue(entity, collection);
        }

        if (collection is IList list)
        {
            list.Clear();
            foreach (var related in relatedEntities)
            {
                list.Add(related);
            }
        }
        else
        {
            var clearMethod = collection.GetType().GetMethod("Clear");
            var addMethod = collection.GetType().GetMethod("Add", [targetClrType]);
            if (clearMethod is null || addMethod is null)
            {
                return new(
                    "unsupported_collection",
                    $"Collection property '{field.JsonName}' does not support Clear/Add."
                );
            }

            clearMethod.Invoke(collection, null);
            foreach (var related in relatedEntities)
            {
                addMethod.Invoke(collection, [related]);
            }
        }

        return null;
    }

    private static Func<
        DbContext,
        IReadOnlyList<string>,
        CancellationToken,
        Task<(List<object> Entities, List<string> MissingKeys)>
    > CreateRelatedEntityLoader(Type targetClrType) =>
        LoadRelatedMethod
            .MakeGenericMethod(targetClrType)
            .CreateDelegate<
                Func<
                    DbContext,
                    IReadOnlyList<string>,
                    CancellationToken,
                    Task<(List<object> Entities, List<string> MissingKeys)>
                >
            >();

    private static async Task<(
        List<object> Entities,
        List<string> MissingKeys
    )> LoadRelatedEntitiesAsync<TTarget>(
        DbContext db,
        IReadOnlyList<string> keys,
        CancellationToken cancellationToken
    )
        where TTarget : class
    {
        if (keys.Count == 0)
        {
            return ([], []);
        }

        var keyAccessor = EfCoreMcpKeyAccessor.Get(db.Model, typeof(TTarget));
        var parsedKeys = new object?[keys.Count];
        var validRawKeys = new List<string>(keys.Count);

        for (var i = 0; i < keys.Count; i++)
        {
            if (TryParsePrimaryKey(keys[i], keyAccessor.ClrType, out var parsed))
            {
                parsedKeys[i] = parsed;
                validRawKeys.Add(keys[i]);
            }
        }

        if (validRawKeys.Count == 0)
        {
            return ([], [.. keys]);
        }

        var predicate = EfCoreResourceKey.CreatePredicate<TTarget>(db, validRawKeys);
        var loaded = await db.Set<TTarget>().Where(predicate).ToListAsync(cancellationToken);

        var comparer =
            keyAccessor.ClrType == typeof(string)
                ? (IEqualityComparer<object>)StringComparer.OrdinalIgnoreCase
                : EqualityComparer<object>.Default;
        var byKey = new Dictionary<object, object>(loaded.Count, comparer);
        foreach (var entity in loaded)
        {
            if (keyAccessor.GetRaw(entity) is { } keyValue)
            {
                byKey.TryAdd(keyValue, entity);
            }
        }

        var found = new List<object>(loaded.Count);
        var missing = new List<string>();
        for (var i = 0; i < keys.Count; i++)
        {
            if (parsedKeys[i] is { } parsed && byKey.TryGetValue(parsed, out var entity))
            {
                found.Add(entity);
            }
            else
            {
                missing.Add(keys[i]);
            }
        }

        return (found, missing);
    }

    private static bool TryParsePrimaryKey(string key, Type? clrType, out object? parsed)
    {
        if (clrType == typeof(int))
        {
            if (int.TryParse(key, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i))
            {
                parsed = i;
                return true;
            }
        }
        else if (clrType == typeof(long))
        {
            if (long.TryParse(key, NumberStyles.Integer, CultureInfo.InvariantCulture, out var l))
            {
                parsed = l;
                return true;
            }
        }
        else if (clrType == typeof(Guid))
        {
            if (Guid.TryParse(key, out var g))
            {
                parsed = g;
                return true;
            }
        }
        else if (clrType == typeof(string))
        {
            parsed = key;
            return true;
        }

        parsed = null;
        return false;
    }

    private static void ValidateObjectRecursive(
        object instance,
        IEntityType? entityType,
        string? prefix,
        IServiceProvider services,
        List<McpValidationError> errors
    )
    {
        ResourceMcpWriteBinder.ValidateObject(instance, prefix, services, errors);

        if (entityType is null)
        {
            return;
        }

        foreach (var nav in entityType.GetNavigations())
        {
            if (
                !nav.TargetEntityType.IsOwned()
                || nav.IsCollection
                || nav.PropertyInfo is not { } navProp
            )
            {
                continue;
            }

            var ownedValue = navProp.GetValue(instance);
            if (ownedValue is not null)
            {
                var nextPrefix = prefix is null ? navProp.Name : $"{prefix}.{navProp.Name}";
                ValidateObjectRecursive(
                    ownedValue,
                    nav.TargetEntityType,
                    nextPrefix,
                    services,
                    errors
                );
            }
        }
    }
}

internal sealed record ResolvedWriteField(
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
    string? ReferenceResourceSlug,
    IEntityType? TargetEntityType,
    McpFieldConstraints? Constraints,
    Func<object, object?> Getter
) : IMcpWriteField;
