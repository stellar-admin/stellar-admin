using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using StellarAdmin.Resources;
using StellarAdmin.Resources.Editors;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.EntityFrameworkCore;

internal readonly record struct EfCoreIncludePathEntry(string Path, bool IsCollection);

internal sealed record EfCoreIncludePlan(string[] Paths, bool HasMultipleCollections);

internal sealed record EfCoreFindIncludePlans(
    EfCoreIncludePlan Combined,
    EfCoreIncludePlan View,
    EfCoreIncludePlan Edit
);

internal static class EfCoreIncludePlanner<TEntity>
    where TEntity : class
{
    private static readonly ConditionalWeakTable<IEntityType, IncludeCache> Caches = [];

    public static IQueryable<TEntity> ApplyDisplayIncludes(
        IQueryable<TEntity> query,
        DatabaseFacade database,
        IEntityType entityType,
        EfCoreResourceTitles titles,
        IReadOnlyList<LambdaExpression> fields,
        Func<LambdaExpression, string, LambdaExpression> checkParameter
    )
    {
        if (fields.Count == 0)
        {
            return query;
        }

        var cache = Caches.GetValue(entityType, static _ => new IncludeCache());
        var titleIncludes = cache.DisplayIncludesByTitles.GetValue(
            titles,
            static _ => new ConditionalWeakTable<LambdaExpression, EfCoreIncludePathEntry[]>()
        );

        HashSet<string>? seen = null;
        string? firstPath = null;
        var collectionIncludes = 0;

        foreach (var field in fields)
        {
            var checkedField = checkParameter(field, nameof(ResourceListRequest.Fields));
            if (!titleIncludes.TryGetValue(checkedField, out var entries))
            {
                entries = ComputeDisplayIncludeEntries(entityType, titles, checkedField);
                titleIncludes.AddOrUpdate(checkedField, entries);
            }

            foreach (var entry in entries)
            {
                if (firstPath is null)
                {
                    firstPath = entry.Path;
                }
                else if (seen is null)
                {
                    if (string.Equals(firstPath, entry.Path, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    seen = new HashSet<string>(StringComparer.Ordinal) { firstPath, entry.Path };
                }
                else if (!seen.Add(entry.Path))
                {
                    continue;
                }

                query = query.Include(entry.Path);
                if (entry.IsCollection)
                {
                    collectionIncludes++;
                }
            }
        }

        if (collectionIncludes > 1)
        {
            query = EfCorePersistenceHelpers.ApplySplitQueryIfRelational(query, database);
        }

        return query;
    }

    public static EfCoreFindIncludePlans GetFindIncludePlans(
        IEntityType entityType,
        ResourceOptions<TEntity> resourceOptions,
        EfCoreResourceOptions<TEntity> efCoreOptions,
        ResourceReferences references,
        EfCoreResourceTitles titles
    )
    {
        var cache = Caches.GetValue(entityType, static _ => new IncludeCache());
        if (cache.FindIncludePlans.TryGetValue(resourceOptions, out var plans))
        {
            return plans;
        }

        plans = BuildFindIncludePlans(
            entityType,
            resourceOptions,
            efCoreOptions,
            references,
            titles
        );
        cache.FindIncludePlans.AddOrUpdate(resourceOptions, plans);

        return plans;
    }

    public static IQueryable<TEntity> ApplyIncludePlan(
        IQueryable<TEntity> query,
        DatabaseFacade database,
        EfCoreIncludePlan plan
    )
    {
        foreach (var path in plan.Paths)
        {
            query = query.Include(path);
        }

        if (plan.HasMultipleCollections)
        {
            query = EfCorePersistenceHelpers.ApplySplitQueryIfRelational(query, database);
        }

        return query;
    }

    private static EfCoreIncludePathEntry[] ComputeDisplayIncludeEntries(
        IEntityType entityType,
        EfCoreResourceTitles titles,
        LambdaExpression expression
    ) =>
        FindDisplayIncludePaths(entityType, titles, expression)
            .Distinct(StringComparer.Ordinal)
            .Select(path => new EfCoreIncludePathEntry(
                path,
                EfCorePersistenceHelpers.ContainsCollectionNavigation(entityType, path)
            ))
            .ToArray();

    private static EfCoreFindIncludePlans BuildFindIncludePlans(
        IEntityType entityType,
        ResourceOptions<TEntity> resourceOptions,
        EfCoreResourceOptions<TEntity> efCoreOptions,
        ResourceReferences references,
        EfCoreResourceTitles titles
    )
    {
        // A model that wraps the entity names its fields and reads its display fields through the entity's property
        var edit = resourceOptions.Edit;
        var view = resourceOptions.View;
        var editEntity = EfCoreResourceOptions<TEntity>.Find(edit, efCoreOptions.EditEntity);
        var editFields = editEntity is null ? [] : edit!.Fields;
        var lookupIncludes = editFields.SelectMany(field =>
            (
                field.Editor is LookupSelectEditor lookupSelect
                    ? lookupSelect.Items
                        ?? (
                            lookupSelect.Resource is { } resource
                                ? references.GetItems(resource)
                                : null
                        )
                    : null
            )
                is IEfCoreLookupReference reference
            && editEntity!.FindEntityFieldName(field) is { } fieldName
                ? reference.FindIncludePaths(entityType, fieldName)
                : []
        );
        var editDisplayExpressions = (
            editEntity is null ? [] : edit!.DisplayFields.Concat(edit.Summary?.Fields ?? [])
        )
            .Select(field => editEntity!.FindEntityExpression(field.FieldExpression))
            .OfType<LambdaExpression>();
        var collections = editFields.Select(field =>
            (field.Binder as IManyToManyFieldBinder)?.NavigationName
        );
        var viewDisplayExpressions = (
            view?.ModelType == typeof(TEntity)
                ? view.Fields.Concat(view.Summary?.Fields ?? [])
                : []
        )
            .Select(field => field.FieldExpression)
            .OfType<LambdaExpression>();

        var viewPlan = CreateIncludePlan(
            entityType,
            viewDisplayExpressions.SelectMany(expression =>
                FindDisplayIncludePaths(entityType, titles, expression)
            )
        );
        var editPlan = CreateIncludePlan(
            entityType,
            lookupIncludes
                .Concat(collections)
                .Concat(
                    editDisplayExpressions.SelectMany(expression =>
                        FindDisplayIncludePaths(entityType, titles, expression)
                    )
                )
        );
        var combinedPlan =
            viewPlan.Paths.Length == 0 ? editPlan
            : editPlan.Paths.Length == 0 ? viewPlan
            : CreateIncludePlan(entityType, viewPlan.Paths.Concat(editPlan.Paths));

        return new(combinedPlan, viewPlan, editPlan);
    }

    private static EfCoreIncludePlan CreateIncludePlan(
        IEntityType entityType,
        IEnumerable<string?> rawPaths
    )
    {
        var paths = rawPaths.OfType<string>().Distinct(StringComparer.Ordinal).ToArray();
        var collectionIncludes = 0;
        foreach (var path in paths)
        {
            if (EfCorePersistenceHelpers.ContainsCollectionNavigation(entityType, path))
            {
                collectionIncludes++;
            }
        }

        return new(paths, collectionIncludes > 1);
    }

    private static IEnumerable<string> FindDisplayIncludePaths(
        IEntityType entityType,
        EfCoreResourceTitles titles,
        LambdaExpression expression
    ) =>
        EfCorePropertyPaths
            .FindDisplayIncludePaths(entityType, expression)
            .Concat(
                EfCorePropertyPaths.FindTitleIncludePaths(
                    entityType,
                    expression,
                    titles.FindIncludePaths
                )
            );

    private sealed class IncludeCache
    {
        public ConditionalWeakTable<
            EfCoreResourceTitles,
            ConditionalWeakTable<LambdaExpression, EfCoreIncludePathEntry[]>
        > DisplayIncludesByTitles { get; } = [];

        public ConditionalWeakTable<
            ResourceOptions<TEntity>,
            EfCoreFindIncludePlans
        > FindIncludePlans { get; } = [];
    }
}
