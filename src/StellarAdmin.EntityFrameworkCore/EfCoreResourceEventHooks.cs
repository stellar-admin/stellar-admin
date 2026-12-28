using System.Collections.Concurrent;
using System.Reflection;

namespace StellarAdmin.EntityFrameworkCore;

[Flags]
internal enum EfCoreResourceEventHooks
{
    None = 0,
    Querying = 1 << 0,
    Creating = 1 << 1,
    Created = 1 << 2,
    Updating = 1 << 3,
    Updated = 1 << 4,
    Deleting = 1 << 5,
    Deleted = 1 << 6,
}

internal static class EfCoreResourceEventHookDetector
{
    private static readonly ConcurrentDictionary<Type, EfCoreResourceEventHooks> s_overriddenHooks =
        new();

    internal static EfCoreResourceEventHooks GetOverriddenHooks<TEntity>(Type eventsType)
        where TEntity : class
    {
        var baseType = typeof(EfCoreResourceEvents<TEntity>);
        if (eventsType == baseType)
        {
            return EfCoreResourceEventHooks.None;
        }

        return s_overriddenHooks.GetOrAdd(
            eventsType,
            static (type, baseEventsType) => DetectOverriddenHooks<TEntity>(type, baseEventsType),
            baseType
        );
    }

    private static EfCoreResourceEventHooks DetectOverriddenHooks<TEntity>(
        Type type,
        Type baseType
    )
        where TEntity : class
    {
        var hooks = EfCoreResourceEventHooks.None;

        if (
            IsOverridden(
                type,
                baseType,
                nameof(EfCoreResourceEvents<TEntity>.QueryingAsync),
                typeof(EfCoreQueryContext<TEntity>)
            )
        )
        {
            hooks |= EfCoreResourceEventHooks.Querying;
        }

        if (
            IsOverridden(
                type,
                baseType,
                nameof(EfCoreResourceEvents<TEntity>.CreatingAsync),
                typeof(EfCoreSaveContext<TEntity>)
            )
        )
        {
            hooks |= EfCoreResourceEventHooks.Creating;
        }

        if (
            IsOverridden(
                type,
                baseType,
                nameof(EfCoreResourceEvents<TEntity>.CreatedAsync),
                typeof(EfCoreEntityContext<TEntity>)
            )
        )
        {
            hooks |= EfCoreResourceEventHooks.Created;
        }

        if (
            IsOverridden(
                type,
                baseType,
                nameof(EfCoreResourceEvents<TEntity>.UpdatingAsync),
                typeof(EfCoreSaveContext<TEntity>)
            )
        )
        {
            hooks |= EfCoreResourceEventHooks.Updating;
        }

        if (
            IsOverridden(
                type,
                baseType,
                nameof(EfCoreResourceEvents<TEntity>.UpdatedAsync),
                typeof(EfCoreEntityContext<TEntity>)
            )
        )
        {
            hooks |= EfCoreResourceEventHooks.Updated;
        }

        if (
            IsOverridden(
                type,
                baseType,
                nameof(EfCoreResourceEvents<TEntity>.DeletingAsync),
                typeof(EfCoreDeletingContext<TEntity>)
            )
        )
        {
            hooks |= EfCoreResourceEventHooks.Deleting;
        }

        if (
            IsOverridden(
                type,
                baseType,
                nameof(EfCoreResourceEvents<TEntity>.DeletedAsync),
                typeof(EfCoreDeleteContext<TEntity>)
            )
        )
        {
            hooks |= EfCoreResourceEventHooks.Deleted;
        }

        return hooks;
    }

    private static bool IsOverridden(
        Type type,
        Type baseType,
        string methodName,
        Type contextType
    ) =>
        type.GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.Public,
            binder: null,
            [contextType, typeof(CancellationToken)],
            modifiers: null
        )?.DeclaringType != baseType;
}
