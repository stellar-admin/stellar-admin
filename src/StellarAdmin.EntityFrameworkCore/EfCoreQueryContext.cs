using Microsoft.EntityFrameworkCore;

namespace StellarAdmin.EntityFrameworkCore;

/// <summary>
///     Provides the query and services that a resource's <c>OnQuerying</c> event receives.
/// </summary>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
public sealed class EfCoreQueryContext<TEntity>
    where TEntity : class
{
    private IQueryable<TEntity> _query;

    /// <summary>
    ///     Gets the database context that runs the query.
    /// </summary>
    public DbContext Db { get; }

    /// <summary>
    ///     Gets the operation that is querying the entities.
    /// </summary>
    public EfCoreQueryKind Kind { get; }

    /// <summary>
    ///     Gets or sets the query that loads the entities.
    /// </summary>
    /// <exception cref="ArgumentNullException">
    ///     The assigned value is <see langword="null" />.
    /// </exception>
    public IQueryable<TEntity> Query
    {
        get => _query;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _query = value;
        }
    }

    /// <summary>
    ///     Gets the request's services.
    /// </summary>
    public IServiceProvider Services { get; }

    internal EfCoreQueryContext(
        DbContext db,
        IQueryable<TEntity> query,
        EfCoreQueryKind kind,
        IServiceProvider services
    )
    {
        Db = db;
        _query = query;
        Kind = kind;
        Services = services;
    }
}
