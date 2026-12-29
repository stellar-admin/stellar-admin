using System.Collections.Concurrent;
using System.Globalization;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore.Metadata;

namespace StellarAdmin.Mcp.EntityFrameworkCore;

internal static class EfCoreMcpKeyAccessor
{
    private static readonly ConditionalWeakTable<
        IModel,
        ConcurrentDictionary<Type, KeyAccessor>
    > Cache = [];

    private static readonly KeyAccessor Empty = new(null, static _ => null, static _ => null);

    public static KeyAccessor Get(IModel model, Type entityClrType)
    {
        var byType = Cache.GetOrCreateValue(model);
        return byType.GetOrAdd(
            entityClrType,
            static (type, m) => Build(m, type),
            model
        );
    }

    public static string? GetKeyString(IModel model, object entity) =>
        Get(model, entity.GetType()).GetString(entity);

    private static KeyAccessor Build(IModel model, Type entityClrType)
    {
        var pkProperty = model
            .FindEntityType(entityClrType)
            ?.FindPrimaryKey()
            ?.Properties.FirstOrDefault()
            ?.PropertyInfo;

        if (pkProperty is null)
        {
            return Empty;
        }

        var param = Expression.Parameter(typeof(object), "entity");
        var cast = Expression.Convert(param, entityClrType);
        var propAccess = Expression.Property(cast, pkProperty);
        var boxed = Expression.Convert(propAccess, typeof(object));
        var getRaw = Expression.Lambda<Func<object, object?>>(boxed, param).Compile();

        Func<object, string?> getString =
            pkProperty.PropertyType == typeof(string)
                ? entity => (string?)getRaw(entity)
                : entity =>
                {
                    var value = getRaw(entity);
                    return value is null
                        ? null
                        : Convert.ToString(value, CultureInfo.InvariantCulture);
                };

        return new(pkProperty.PropertyType, getRaw, getString);
    }

    internal sealed record KeyAccessor(
        Type? ClrType,
        Func<object, object?> GetRaw,
        Func<object, string?> GetString
    );
}
