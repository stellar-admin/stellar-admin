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
