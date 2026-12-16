using Microsoft.EntityFrameworkCore;

namespace StellarAdmin.EntityFrameworkCore;

/// <summary>
///     Provides the record and services that a resource's entity-level events receive.
/// </summary>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
public class EfCoreEntityContext<TEntity>
    where TEntity : class
{
    /// <summary>
    ///     Gets the database context that loads and saves the entity.
    /// </summary>
    public DbContext Db { get; }

    /// <summary>
    ///     Gets the entity.
    /// </summary>
    public TEntity Entity { get; }

    /// <summary>
    ///     Gets the request's services.
    /// </summary>
    public IServiceProvider Services { get; }

    internal EfCoreEntityContext(DbContext db, TEntity entity, IServiceProvider services)
    {
        Db = db;
        Entity = entity;
        Services = services;
    }
}
