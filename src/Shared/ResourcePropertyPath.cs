using System.Linq.Expressions;
using System.Reflection;

namespace StellarAdmin.Resources;

internal static class ResourcePropertyPath
{
    public static PropertyInfo[]? GetProperties(LambdaExpression expression)
    {
        var properties = new List<PropertyInfo>();
        Expression body = expression.Body;
        while (body is MemberExpression { Member: PropertyInfo property, Expression: { } owner })
        {
            properties.Add(property);
            body = owner;
        }

        if (body != expression.Parameters[0] || properties.Count == 0)
        {
            return null;
        }

        properties.Reverse();
        return [.. properties];
    }

    public static string GetName(IEnumerable<PropertyInfo> properties) =>
        string.Join('.', properties.Select(property => property.Name));

    public static Func<T, object?> CompileGetter<T>(PropertyInfo property)
    {
        var item = Expression.Parameter(typeof(T), "item");
        Expression access = Expression.Property(item, property);
        if (access.Type != typeof(object))
        {
            access = Expression.Convert(access, typeof(object));
        }

        return Expression.Lambda<Func<T, object?>>(access, item).Compile();
    }

    public static Func<object, object?> CompileGetter(
        Type rootType,
        IReadOnlyList<PropertyInfo> properties
    )
    {
        if (properties.Count == 0)
        {
            return static model => model;
        }

        var item = Expression.Parameter(typeof(object), "item");
        var returnTarget = Expression.Label(typeof(object));
        var root = Expression.Variable(rootType, "root");
        var variables = new List<ParameterExpression> { root };
        var body = new List<Expression>
        {
            Expression.IfThen(
                Expression.ReferenceEqual(item, Expression.Constant(null)),
                Expression.Return(returnTarget, Expression.Constant(null, typeof(object)))
            ),
            Expression.Assign(root, Expression.Convert(item, rootType)),
        };

        Expression current = root;
        for (var i = 0; i < properties.Count; i++)
        {
            var property = properties[i];
            if (!current.Type.IsValueType)
            {
                body.Add(
                    Expression.IfThen(
                        Expression.ReferenceEqual(current, Expression.Constant(null)),
                        Expression.Return(returnTarget, Expression.Constant(null, typeof(object)))
                    )
                );
            }
            else if (Nullable.GetUnderlyingType(current.Type) is not null)
            {
                body.Add(
                    Expression.IfThen(
                        Expression.Not(Expression.Property(current, "HasValue")),
                        Expression.Return(returnTarget, Expression.Constant(null, typeof(object)))
                    )
                );
                current = Expression.Property(current, "Value");
            }

            if (
                property.DeclaringType is { } declaringType
                && !declaringType.IsAssignableFrom(current.Type)
            )
            {
                current = Expression.Convert(current, declaringType);
            }

            var access = Expression.Property(current, property);
            if (i < properties.Count - 1)
            {
                var next = Expression.Variable(property.PropertyType, $"p{i}");
                variables.Add(next);
                body.Add(Expression.Assign(next, access));
                current = next;
            }
            else
            {
                Expression result =
                    access.Type == typeof(object)
                        ? access
                        : Expression.Convert(access, typeof(object));
                body.Add(Expression.Label(returnTarget, result));
            }
        }

        return Expression.Lambda<Func<object, object?>>(Expression.Block(variables, body), item)
            .Compile();
    }

    public static object? GetValue(object model, IEnumerable<PropertyInfo> properties)
    {
        object? value = model;
        foreach (var property in properties)
        {
            if (value is null)
            {
                return null;
            }

            value = property.GetValue(value);
        }

        return value;
    }

    public static void SetValue(object model, IReadOnlyList<PropertyInfo> properties, object? value)
    {
        var container = model;
        for (var i = 0; i < properties.Count - 1; i++)
        {
            var property = properties[i];
            var next = property.GetValue(container);
            if (next is null)
            {
                if (
                    property.SetMethod?.IsPublic != true
                    || property.PropertyType.GetConstructor(Type.EmptyTypes) is null
                )
                {
                    return;
                }

                next = Activator.CreateInstance(property.PropertyType)!;
                property.SetValue(container, next);
            }

            container = next;
        }

        properties[^1].SetValue(container, value);
    }
}
