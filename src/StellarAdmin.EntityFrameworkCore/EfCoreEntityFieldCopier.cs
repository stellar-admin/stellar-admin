using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.EntityFrameworkCore;

internal sealed record EfCoreCopyPlan<TEntity>(
    Action<TEntity, TEntity>[] ScalarCopiers,
    IManyToManyFieldBinder[] ManyToManyBinders,
    EfCoreIncludePlan? ManyToManyIncludePlan
)
    where TEntity : class;

internal static class EfCoreEntityFieldCopier<TEntity>
    where TEntity : class
{
    private static readonly MethodInfo CreateParentMethod = typeof(EfCoreEntityFieldCopier<TEntity>)
        .GetMethod(nameof(CreateParent), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly ConditionalWeakTable<
        IEntityType,
        ConditionalWeakTable<
            ResourceEditOptions,
            ConcurrentDictionary<string, EfCoreCopyPlan<TEntity>>
        >
    > CopyPlans = [];

    public static EfCoreCopyPlan<TEntity> GetCopyPlan(
        IEntityType entityType,
        ResourceEditOptions edit,
        EfCoreFormEntity form
    )
    {
        var byEdit = CopyPlans.GetValue(
            entityType,
            static _ =>
                new ConditionalWeakTable<
                    ResourceEditOptions,
                    ConcurrentDictionary<string, EfCoreCopyPlan<TEntity>>
                >()
        );
        var byFormProperty = byEdit.GetValue(
            edit,
            static _ =>
                new ConcurrentDictionary<string, EfCoreCopyPlan<TEntity>>(StringComparer.Ordinal)
        );
        var formKey = form.Property?.Name ?? string.Empty;

        return byFormProperty.GetOrAdd(
            formKey,
            static (_, state) => BuildCopyPlan(state.entityType, state.edit, state.form),
            (entityType, edit, form)
        );
    }

    public static async Task CopyFieldsAsync(
        DbContext db,
        EfCoreCopyPlan<TEntity> plan,
        TEntity target,
        TEntity source,
        CancellationToken cancellationToken
    )
    {
        foreach (var copy in plan.ScalarCopiers)
        {
            copy(target, source);
        }

        foreach (var binder in plan.ManyToManyBinders)
        {
            await binder.CopyAsync(db, target, source, cancellationToken);
        }
    }

    private static EfCoreCopyPlan<TEntity> BuildCopyPlan(
        IEntityType entityType,
        ResourceEditOptions edit,
        EfCoreFormEntity form
    )
    {
        var scalarCopiers = new List<Action<TEntity, TEntity>>();
        var manyToManyBinders = new List<IManyToManyFieldBinder>();

        foreach (var field in edit.Fields)
        {
            if (form.FindEntityPath(field) is not { } properties)
            {
                continue;
            }

            if (field.Binder is IManyToManyFieldBinder binder)
            {
                manyToManyBinders.Add(binder);
                continue;
            }

            var path =
                properties.Count == 1
                    ? properties[0].Name
                    : string.Join('.', properties.Select(segment => segment.Name));
            var leafProperty = EfCoreFormFieldMetadata.FindProperty(entityType, path)!.PropertyInfo!;
            scalarCopiers.Add(CompileFieldCopier(properties, leafProperty, field.FieldName));
        }

        var manyToManyPaths = manyToManyBinders
            .Select(binder => binder.NavigationName)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        return new(
            [.. scalarCopiers],
            [.. manyToManyBinders],
            manyToManyPaths.Length > 0 ? new(manyToManyPaths, manyToManyPaths.Length > 1) : null
        );
    }

    private static Action<TEntity, TEntity> CompileFieldCopier(
        IReadOnlyList<PropertyInfo> properties,
        PropertyInfo leafProperty,
        string fieldName
    )
    {
        var targetParam = Expression.Parameter(typeof(TEntity), "target");
        var sourceParam = Expression.Parameter(typeof(TEntity), "source");

        if (properties.Count == 1)
        {
            var assign = Expression.Assign(
                Expression.Property(targetParam, leafProperty),
                Expression.Property(sourceParam, leafProperty)
            );
            return Expression.Lambda<Action<TEntity, TEntity>>(assign, targetParam, sourceParam)
                .Compile();
        }

        var variables = new List<ParameterExpression>();
        var statements = new List<Expression>();
        var exitLabel = Expression.Label();

        Expression currentTarget = targetParam;
        Expression currentSource = sourceParam;

        for (var i = 0; i < properties.Count - 1; i++)
        {
            var segment = properties[i];
            var nextSource = Expression.Variable(segment.PropertyType, $"s{i}");
            var nextTarget = Expression.Variable(segment.PropertyType, $"t{i}");
            variables.Add(nextSource);
            variables.Add(nextTarget);

            statements.Add(
                Expression.Assign(nextSource, Expression.Property(currentSource, segment))
            );

            if (!segment.PropertyType.IsValueType)
            {
                statements.Add(
                    Expression.IfThen(
                        Expression.Equal(
                            nextSource,
                            Expression.Constant(null, segment.PropertyType)
                        ),
                        Expression.Return(exitLabel)
                    )
                );
            }

            statements.Add(
                Expression.Assign(nextTarget, Expression.Property(currentTarget, segment))
            );

            if (!segment.PropertyType.IsValueType)
            {
                var ctor = segment.PropertyType.GetConstructor(Type.EmptyTypes);
                Expression createParent =
                    ctor is not null
                        ? Expression.New(ctor)
                        : Expression.Convert(
                            Expression.Call(
                                CreateParentMethod,
                                Expression.Constant(segment.PropertyType),
                                Expression.Constant(fieldName)
                            ),
                            segment.PropertyType
                        );

                statements.Add(
                    Expression.IfThen(
                        Expression.Equal(
                            nextTarget,
                            Expression.Constant(null, segment.PropertyType)
                        ),
                        Expression.Block(
                            Expression.Assign(nextTarget, createParent),
                            Expression.Assign(
                                Expression.Property(currentTarget, segment),
                                nextTarget
                            )
                        )
                    )
                );
            }

            currentTarget = nextTarget;
            currentSource = nextSource;
        }

        statements.Add(
            Expression.Assign(
                Expression.Property(currentTarget, leafProperty),
                Expression.Property(currentSource, leafProperty)
            )
        );
        statements.Add(Expression.Label(exitLabel));

        var block = Expression.Block(variables, statements);
        return Expression.Lambda<Action<TEntity, TEntity>>(block, targetParam, sourceParam)
            .Compile();
    }

    private static object CreateParent(Type type, string fieldName) =>
        Activator.CreateInstance(type)
        ?? throw new InvalidOperationException(
            $"{fieldName} has a null parent value on the stored entity and `{type.Name}` couldn't be created."
        );
}
