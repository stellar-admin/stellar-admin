using System.Collections.Concurrent;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;

namespace StellarAdmin.UI;

internal static class DataGridFieldGetters
{
    private static readonly ConcurrentDictionary<
        (Type Type, string Field),
        Func<object, object?>
    > FieldGetters = new ConcurrentDictionary<(Type, string), Func<object, object?>>();

    public static object? GetValue(object item, string field)
    {
        return FieldGetters.GetOrAdd(
            (item.GetType(), field),
            static key => CreateFieldGetter(key.Type, key.Field)
        )(item);
    }

    public static string GetKey(object? item, string field)
    {
        return item is null
            ? ""
            : Convert.ToString(GetValue(item, field), CultureInfo.InvariantCulture) ?? "";
    }

    public static object? GetValue(
        object item,
        Type declaredType,
        string field,
        IReadOnlyList<PropertyInfo> propertyChain
    )
    {
        return FieldGetters.GetOrAdd(
            (declaredType, field),
            static (key, chain) => CreateFieldGetter(key.Type, chain),
            propertyChain
        )(item);
    }

    private static Expression BuildChainAccess(
        Expression instance,
        IReadOnlyList<PropertyInfo> propertyChain,
        int index
    )
    {
        var access = Expression.Property(instance, propertyChain[index]);
        if (index == propertyChain.Count - 1)
        {
            return Expression.Convert(access, typeof(object));
        }

        if (access.Type.IsValueType && Nullable.GetUnderlyingType(access.Type) is null)
        {
            return BuildChainAccess(access, propertyChain, index + 1);
        }

        var value = Expression.Variable(access.Type);
        return Expression.Block(
            typeof(object),
            [value],
            Expression.Assign(value, access),
            Expression.Condition(
                Expression.Equal(value, Expression.Constant(null, value.Type)),
                Expression.Constant(null, typeof(object)),
                BuildChainAccess(value, propertyChain, index + 1)
            )
        );
    }

    private static Func<object, object?> CreateFieldGetter(Type type, string field)
    {
        var segments = field.Split('.');
        var propertyChain = new PropertyInfo[segments.Length];
        var containerType = type;
        for (var i = 0; i < segments.Length; i++)
        {
            propertyChain[i] =
                containerType.GetProperty(segments[i], BindingFlags.Public | BindingFlags.Instance)
                ?? throw new InvalidOperationException(
                    segments.Length == 1
                        ? $"The data grid field '{field}' does not match a public property on '{type}'."
                        : $"The data grid field '{field}' is not valid: '{segments[i]}' is "
                            + $"not a public property on '{containerType}'."
                );
            containerType = propertyChain[i].PropertyType;
        }

        return CreateFieldGetter(type, propertyChain);
    }

    private static Func<object, object?> CreateFieldGetter(
        Type type,
        IReadOnlyList<PropertyInfo> propertyChain
    )
    {
        var itemParameter = Expression.Parameter(typeof(object), "item");
        var body = BuildChainAccess(
            Expression.Convert(itemParameter, type),
            propertyChain,
            index: 0
        );

        return Expression.Lambda<Func<object, object?>>(body, itemParameter).Compile();
    }
}
