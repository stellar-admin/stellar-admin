using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StellarAdmin.Resources;
using StellarAdmin.Resources.Editors;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.EntityFrameworkCore;

internal sealed class EfCoreResourcePostConfigure<TEntity>(
    IServiceScopeFactory scopeFactory,
    EfCoreContexts contexts,
    IOptions<EfCoreResourceOptions<TEntity>> efCore,
    IOptions<EfCoreResourceReferenceOptions<TEntity>> reference
) : IPostConfigureOptions<ResourceOptions<TEntity>>
    where TEntity : class
{
    public void PostConfigure(string? name, ResourceOptions<TEntity> options)
    {
        var entityName = typeof(TEntity).Name;
        var contextType = efCore.Value.ContextType;
        if (contextType is null)
        {
            var matches = contexts.Find(typeof(TEntity));
            if (matches is not [var match])
            {
                options.ReportUnavailable(
                    matches.Count > 1
                        ? EfCoreConfigurationEvents.AmbiguousDbContext
                        : EfCoreConfigurationEvents.EntityNotMapped,
                    $"{options.PluralLabel} is hidden, and its pages return 404, because {contexts.DescribeMissing(typeof(TEntity), matches)}.",
                    matches.Count > 1
                        ? $"Call `UseDbContext<{matches[0].Name}>()` on the resource to pick a context."
                        : $"Add a `DbSet<{entityName}>` to a DbContext registered with `AddDbContext`."
                );

                return;
            }

            contextType = match;
        }

        // Options are cached. Use a separate scope to read metadata without retaining a DbContext.
        using var scope = scopeFactory.CreateScope();
        var db = (DbContext)scope.ServiceProvider.GetRequiredService(contextType);
        if (db.Model.FindEntityType(typeof(TEntity)) is not { } entity)
        {
            options.ReportUnavailable(
                EfCoreConfigurationEvents.EntityNotMapped,
                $"{options.PluralLabel} is hidden, and its pages return 404, because `{contextType.Name}` has no `{entityName}` entity.",
                $"Add a `DbSet<{entityName}>` to `{contextType.Name}`, or pick another context with `UseDbContext`."
            );

            return;
        }

        var keys = entity.FindPrimaryKey()?.Properties;
        if (
            keys is not { Count: 1 }
            || keys[0].PropertyInfo is not { GetMethod.IsPublic: true } property
            || !(
                property.PropertyType == typeof(int)
                || property.PropertyType == typeof(long)
                || property.PropertyType == typeof(Guid)
                || property.PropertyType == typeof(string)
            )
        )
        {
            options.ReportUnavailable(
                EfCoreConfigurationEvents.UnsupportedPrimaryKey,
                $"{options.PluralLabel} is hidden, and its pages return 404, because `{typeof(TEntity).Name}` has no primary key the admin panel supports.",
                $"Give `{typeof(TEntity).Name}` one primary-key property with a public getter, of type `int`, `long`, `Guid` or `string`."
            );

            return;
        }

        options.UseKey(property);
        DisableEntitySorting(options, entity);
        EfCoreResourceReference.Configure(options, reference.Value, db, contextType, property);

        ConfigureForm(options, entity, options.Create, efCore.Value.CreateEntity, contextType);
        ConfigureForm(options, entity, options.Edit, efCore.Value.EditEntity, contextType);
    }

    private static void ConfigureForm(
        ResourceOptions<TEntity> options,
        IEntityType entity,
        ResourceFormOptions? form,
        EfCoreFormEntity? configuredEntity,
        Type contextType
    )
    {
        if (EfCoreResourceOptions<TEntity>.Find(form, configuredEntity) is not { } formEntity)
        {
            return;
        }

        InferReferencedResources(entity, form!, formEntity);
        UseManyToManyBinders(options, entity, form!, formEntity, contextType);
        RemoveUnsupportedFormFields(options, entity, form!, formEntity);
    }

    // A collection or a related record has no single value to order rows by, unless the column sorts by an expression
    // of its own. A table with a handler sorts its own rows
    private static void DisableEntitySorting(ResourceOptions<TEntity> options, IEntityType entity)
    {
        foreach (
            var column in options
                .Index.RecordTables.SelectMany(table => table.SortableColumns)
                .Where(column => column.SortExpression is null)
        )
        {
            if (EfCorePropertyPaths.GetPropertyPath(column.FieldExpression) is not { } path)
            {
                continue;
            }

            if (!EfCorePropertyPaths.CanInclude(entity, path))
            {
                column.DisableSorting();
                options.ReportProblem(
                    EfCoreConfigurationEvents.SortableCollectionColumn,
                    $"The `{column.FieldName}` column isn't sortable because it reads a collection.",
                    "Remove `Sortable()`, or sort the column by an expression with `Sortable(selector)`.",
                    column
                );
            }
            else if (EfCorePropertyPaths.EndsAtNavigation(entity, path))
            {
                column.DisableSorting();
                options.ReportProblem(
                    EfCoreConfigurationEvents.SortableNavigationColumn,
                    $"The `{column.FieldName}` column isn't sortable because it shows a related record.",
                    "Sort the column by one of the record's properties with `Sortable(selector)`.",
                    column
                );
            }
        }
    }

    private static string FormName(ResourceOptions<TEntity> options, ResourceFormOptions form) =>
        form == options.Create ? "create" : "edit";

    // A choice or lookup editor without items on a foreign key or many-to-many field takes them from the related
    // entity's resource, and a field with no editor gets a lookup select editor for it
    private static void InferReferencedResources(
        IEntityType entity,
        ResourceFormOptions form,
        EfCoreFormEntity formEntity
    )
    {
        foreach (var field in form.Fields)
        {
            if (formEntity.FindEntityPath(field) is not [var segment])
            {
                continue;
            }

            var related =
                entity.FindSkipNavigation(segment.Name)?.TargetEntityType
                ?? (
                    entity
                        .FindProperty(segment.Name)
                        ?.GetContainingForeignKeys()
                        .Where(foreignKey => foreignKey.Properties.Count == 1)
                        .Select(foreignKey => foreignKey.PrincipalEntityType)
                        .Distinct()
                        .ToArray()
                        is [var principal]
                        ? principal
                        : null
                );
            if (related is { HasSharedClrType: false })
            {
                field.InferResource(related.ClrType);
            }
        }
    }

    // Keys, concurrency tokens, properties EF Core doesn't save and properties without a public setter can't be saved
    // from a form
    private static void RemoveUnsupportedFormFields(
        ResourceOptions<TEntity> options,
        IEntityType entity,
        ResourceFormOptions form,
        EfCoreFormEntity formEntity
    )
    {
        var isCreate = form == options.Create;
        foreach (
            var field in form.Fields.Where(field => field.Binder is not IManyToManyFieldBinder)
        )
        {
            // A field of the wrapping model only isn't saved to the entity
            if (formEntity.FindEntityFieldName(field) is not { } entityFieldName)
            {
                continue;
            }

            var property = EfCoreFormFieldMetadata.FindProperty(entity, entityFieldName);
            var name = $"`{typeof(TEntity).Name}.{entityFieldName}`";
            var saveBehavior =
                property is null ? PropertySaveBehavior.Save
                : isCreate ? property.GetBeforeSaveBehavior()
                : property.GetAfterSaveBehavior();
            var problem = property switch
            {
                null => (
                    $"{name} isn't a property that EF Core maps",
                    "Remove the field from the form."
                ),
                _ when property.IsPrimaryKey() => (
                    $"{name} is the primary key",
                    "Remove the field from the form."
                ),
                { IsConcurrencyToken: true } => (
                    $"{name} is a concurrency token",
                    "Remove the field from the form."
                ),
                _ when saveBehavior != PropertySaveBehavior.Save => (
                    property.ValueGenerated != ValueGenerated.Never
                        ? $"the database generates {name}"
                        : $"EF Core doesn't save {name}",
                    "Remove the field from the form."
                ),
                { PropertyInfo: not { SetMethod.IsPublic: true } } => (
                    $"{name} has no public setter",
                    $"Add a public setter to {name}, or remove the field from the form."
                ),
                _ => ((string Cause, string Fix)?)null,
            };
            if (problem is var (cause, fix))
            {
                form.RemoveField(field);
                options.ReportProblem(
                    EfCoreConfigurationEvents.UnsupportedFormField,
                    $"The `{field.FieldName}` field isn't on the {FormName(options, form)} form because {cause}.",
                    fix,
                    field
                );
            }
        }
    }

    // A many-to-many navigation without an entity type for its join table binds as the keys of its related entities.
    // A navigation that can't be bound, or an editor that selects one item, leaves the field out. A field with no
    // editor gets a lookup select editor once its related entity's resource is found.
    private static void UseManyToManyBinders(
        ResourceOptions<TEntity> options,
        IEntityType entity,
        ResourceFormOptions form,
        EfCoreFormEntity formEntity,
        Type contextType
    )
    {
        foreach (var field in form.Fields)
        {
            if (
                formEntity.FindEntityPath(field) is not [var segment]
                || entity.FindSkipNavigation(segment.Name) is not { } navigation
            )
            {
                continue;
            }

            if (
                navigation.PropertyInfo is not { } property
                || navigation.TargetEntityType.FindPrimaryKey()?.Properties
                    is not [{ PropertyInfo: { } key }]
            )
            {
                form.RemoveField(field);
                options.ReportProblem(
                    EfCoreConfigurationEvents.UnsupportedManyToManyField,
                    $"The `{field.FieldName}` field isn't on the {FormName(options, form)} form because `{typeof(TEntity).Name}.{segment.Name}` is a many-to-many field without a navigation property, or its related entities don't have one primary-key property.",
                    $"Give `{typeof(TEntity).Name}` a navigation property for `{segment.Name}`, and its related entities one primary-key property.",
                    field
                );
                continue;
            }

            // A built-in single-value editor would show nothing selected and save at most one related entity
            if (
                field.Editor is not null
                && field.Editor.GetType().Assembly == typeof(FieldEditor).Assembly
                && field.Editor
                    is not (
                        CheckboxGroupEditor
                        or LookupSelectEditor
                        or SelectEditor
                        or ToggleGroupEditor
                    )
            )
            {
                form.RemoveField(field);
                options.ReportProblem(
                    EfCoreConfigurationEvents.SingleValueManyToManyEditor,
                    $"The `{field.FieldName}` field isn't on the {FormName(options, form)} form because `{typeof(TEntity).Name}.{segment.Name}` is a many-to-many field, and its editor selects one item.",
                    "Call `UseCheckboxGroupEditor`, `UseSelectEditor`, `UseToggleGroupEditor` or `UseLookupSelectEditor` on the field.",
                    field
                );
                continue;
            }

            var binderType = typeof(ManyToManyFieldBinder<,>).MakeGenericType(
                navigation.TargetEntityType.ClrType,
                key.PropertyType
            );
            field.UseBinder(
                (FieldBinder)
                    Activator.CreateInstance(
                        binderType,
                        contextType,
                        formEntity.Property,
                        property,
                        key
                    )!
            );
        }
    }
}
