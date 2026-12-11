using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.EntityFrameworkCore;

// The EF Core settings of a resource that aren't part of its admin panel options
internal sealed class EfCoreResourceOptions<TEntity>
    where TEntity : class
{
    // The context UseDbContext pins; otherwise, the one that maps the entity is found
    internal Type? ContextType { get; set; }

    // Where the create and edit forms' models hold the entity, when the EF builders configured them
    internal EfCoreFormEntity? CreateEntity { get; set; }

    internal EfCoreFormEntity? EditEntity { get; set; }

    internal EfCoreResourceEvents<TEntity> Events { get; set; } = new();

    // The events class UseEvents registers, which replaces Events
    internal Type? EventsType { get; set; }

    internal bool HasEvents { get; set; }

    internal EfCoreResourceEvents<TEntity>? GetEvents(IServiceProvider services) =>
        !HasEvents ? null
        : EventsType is { } type ? (EfCoreResourceEvents<TEntity>)services.GetRequiredService(type)
        : Events;

    internal async Task<IQueryable<TEntity>> QueryAsync(
        DbContext db,
        IServiceProvider services,
        IQueryable<TEntity> query,
        EfCoreQueryKind kind,
        CancellationToken cancellationToken
    )
    {
        if (GetEvents(services) is not { } events)
        {
            return query;
        }

        var context = new EfCoreQueryContext<TEntity>(db, query, kind, services);
        await events.QueryingAsync(context, cancellationToken);

        return context.Query;
    }

    // Where a form's model holds the entity: as configured for the form's model, the model itself when it's the entity,
    // or null for a model of the app's own handler
    internal static EfCoreFormEntity? Find(
        ResourceFormOptions? form,
        EfCoreFormEntity? configured
    ) =>
        form switch
        {
            null => null,
            ResourceCreateOptions { ModelType: var type } when configured?.ModelType == type =>
                configured,
            ResourceEditOptions { ModelType: var type } when configured?.ModelType == type =>
                configured,
            ResourceCreateOptions { ModelType: var type } when type == typeof(TEntity) =>
                EfCoreFormEntity.Self(typeof(TEntity)),
            ResourceEditOptions { ModelType: var type } when type == typeof(TEntity) =>
                EfCoreFormEntity.Self(typeof(TEntity)),
            _ => null,
        };
}
