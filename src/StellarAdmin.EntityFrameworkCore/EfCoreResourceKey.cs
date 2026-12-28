using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace StellarAdmin.EntityFrameworkCore;

internal static class EfCoreResourceKey
{
    private static readonly ConditionalWeakTable<IEntityType, KeyMetadata> KeyMetadataCache = [];

    private static readonly PropertyInfo ValueBoxIntProperty = typeof(ValueBox<int>).GetProperty(
        nameof(ValueBox<int>.Value)
    )!;
    private static readonly PropertyInfo ValueBoxLongProperty = typeof(ValueBox<long>).GetProperty(
        nameof(ValueBox<long>.Value)
    )!;
    private static readonly PropertyInfo ValueBoxGuidProperty = typeof(ValueBox<Guid>).GetProperty(
        nameof(ValueBox<Guid>.Value)
    )!;
    private static readonly PropertyInfo ValueBoxStringProperty =
        typeof(ValueBox<string>).GetProperty(nameof(ValueBox<string>.Value))!;

    private static readonly PropertyInfo ValueBoxIntArrayProperty =
        typeof(ValueBox<int[]>).GetProperty(nameof(ValueBox<int[]>.Value))!;
    private static readonly PropertyInfo ValueBoxLongArrayProperty =
        typeof(ValueBox<long[]>).GetProperty(nameof(ValueBox<long[]>.Value))!;
    private static readonly PropertyInfo ValueBoxGuidArrayProperty =
        typeof(ValueBox<Guid[]>).GetProperty(nameof(ValueBox<Guid[]>.Value))!;
    private static readonly PropertyInfo ValueBoxStringArrayProperty =
        typeof(ValueBox<string[]>).GetProperty(nameof(ValueBox<string[]>.Value))!;

    private static readonly MethodInfo EnumerableContainsDefinition = typeof(Enumerable)
        .GetMethods(BindingFlags.Public | BindingFlags.Static)
        .Single(method =>
            method.Name == nameof(Enumerable.Contains) && method.GetParameters().Length == 2
        );
    private static readonly MethodInfo ContainsIntMethod =
        EnumerableContainsDefinition.MakeGenericMethod(typeof(int));
    private static readonly MethodInfo ContainsLongMethod =
        EnumerableContainsDefinition.MakeGenericMethod(typeof(long));
    private static readonly MethodInfo ContainsGuidMethod =
        EnumerableContainsDefinition.MakeGenericMethod(typeof(Guid));
    private static readonly MethodInfo ContainsStringMethod =
        EnumerableContainsDefinition.MakeGenericMethod(typeof(string));

    // Matches the entity whose primary key is the resource ID; false when the ID is not a valid key value
    public static bool TryCreatePredicate<TEntity>(
        DbContext db,
        string id,
        out Expression<Func<TEntity, bool>> predicate
    )
        where TEntity : class
    {
        var key = GetKeyMetadata<TEntity>(db);
        MemberExpression? valueExpression;

        if (key.ClrType == typeof(int))
        {
            if (
                !int.TryParse(
                    id,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out var number
                )
            )
            {
                predicate = null!;
                return false;
            }

            valueExpression = Expression.Property(
                Expression.Constant(new ValueBox<int>(number), typeof(ValueBox<int>)),
                ValueBoxIntProperty
            );
        }
        else if (key.ClrType == typeof(long))
        {
            if (
                !long.TryParse(
                    id,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out var longNumber
                )
            )
            {
                predicate = null!;
                return false;
            }

            valueExpression = Expression.Property(
                Expression.Constant(new ValueBox<long>(longNumber), typeof(ValueBox<long>)),
                ValueBoxLongProperty
            );
        }
        else if (key.ClrType == typeof(Guid))
        {
            if (!Guid.TryParse(id, out var guid))
            {
                predicate = null!;
                return false;
            }

            valueExpression = Expression.Property(
                Expression.Constant(new ValueBox<Guid>(guid), typeof(ValueBox<Guid>)),
                ValueBoxGuidProperty
            );
        }
        else if (key.ClrType == typeof(string))
        {
            valueExpression = Expression.Property(
                Expression.Constant(new ValueBox<string>(id), typeof(ValueBox<string>)),
                ValueBoxStringProperty
            );
        }
        else
        {
            predicate = null!;
            return false;
        }

        predicate = Expression.Lambda<Func<TEntity, bool>>(
            Expression.Equal(key.PropertyAccess, valueExpression),
            key.Parameter
        );

        return true;
    }

    // Matches the entities whose primary key is one of the resource IDs; IDs that are not valid key values match nothing
    public static Expression<Func<TEntity, bool>> CreatePredicate<TEntity>(
        DbContext db,
        IEnumerable<string> ids
    )
        where TEntity : class
    {
        var key = GetKeyMetadata<TEntity>(db);
        MethodInfo containsMethod;
        MemberExpression valuesExpression;

        if (key.ClrType == typeof(int))
        {
            var keys = new List<int>();
            foreach (var id in ids)
            {
                if (
                    int.TryParse(
                        id,
                        NumberStyles.Integer,
                        CultureInfo.InvariantCulture,
                        out var number
                    )
                )
                {
                    keys.Add(number);
                }
            }

            containsMethod = ContainsIntMethod;
            valuesExpression = Expression.Property(
                Expression.Constant(new ValueBox<int[]>([.. keys]), typeof(ValueBox<int[]>)),
                ValueBoxIntArrayProperty
            );
        }
        else if (key.ClrType == typeof(long))
        {
            var keys = new List<long>();
            foreach (var id in ids)
            {
                if (
                    long.TryParse(
                        id,
                        NumberStyles.Integer,
                        CultureInfo.InvariantCulture,
                        out var longNumber
                    )
                )
                {
                    keys.Add(longNumber);
                }
            }

            containsMethod = ContainsLongMethod;
            valuesExpression = Expression.Property(
                Expression.Constant(new ValueBox<long[]>([.. keys]), typeof(ValueBox<long[]>)),
                ValueBoxLongArrayProperty
            );
        }
        else if (key.ClrType == typeof(Guid))
        {
            var keys = new List<Guid>();
            foreach (var id in ids)
            {
                if (Guid.TryParse(id, out var guid))
                {
                    keys.Add(guid);
                }
            }

            containsMethod = ContainsGuidMethod;
            valuesExpression = Expression.Property(
                Expression.Constant(new ValueBox<Guid[]>([.. keys]), typeof(ValueBox<Guid[]>)),
                ValueBoxGuidArrayProperty
            );
        }
        else if (key.ClrType == typeof(string))
        {
            var keys = ids as string[] ?? ids.ToArray();

            containsMethod = ContainsStringMethod;
            valuesExpression = Expression.Property(
                Expression.Constant(new ValueBox<string[]>(keys), typeof(ValueBox<string[]>)),
                ValueBoxStringArrayProperty
            );
        }
        else
        {
            var empty = Array.CreateInstance(key.ClrType, 0);
            var arrayType = key.ClrType.MakeArrayType();
            var boxType = typeof(ValueBox<>).MakeGenericType(arrayType);
            var box = Activator.CreateInstance(boxType, empty)!;

            containsMethod = EnumerableContainsDefinition.MakeGenericMethod(key.ClrType);
            valuesExpression = Expression.Property(
                Expression.Constant(box, boxType),
                nameof(ValueBox<object>.Value)
            );
        }

        return Expression.Lambda<Func<TEntity, bool>>(
            Expression.Call(containsMethod, valuesExpression, key.PropertyAccess),
            key.Parameter
        );
    }

    private static KeyMetadata GetKeyMetadata<TEntity>(DbContext db)
        where TEntity : class
    {
        var entityType = db.Model.FindEntityType(typeof(TEntity))!;
        return KeyMetadataCache.GetValue(entityType, CreateKeyMetadata);
    }

    private static KeyMetadata CreateKeyMetadata(IEntityType entityType)
    {
        var property = entityType.FindPrimaryKey()!.Properties.Single();
        var parameter = Expression.Parameter(entityType.ClrType, "entity");
        var propertyAccess = Expression.Property(parameter, property.Name);

        return new(property.ClrType, parameter, propertyAccess);
    }

    private sealed record KeyMetadata(
        Type ClrType,
        ParameterExpression Parameter,
        MemberExpression PropertyAccess
    );

    // Wraps a value in a closure-like member access so EF Core emits a SQL parameter instead of an inline literal
    private sealed class ValueBox<T>(T value)
    {
        public T Value { get; } = value;
    }
}
