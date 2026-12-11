using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using StellarAdmin.Resources;

namespace StellarAdmin.EntityFrameworkCore;

/// <summary>
///     Provides the record that is about to be deleted, and lets an event reject the delete or
///     handle it itself.
/// </summary>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
/// <remarks>
///     The entity is tracked by <see cref="EfCoreDeleteContext{TEntity}.Db" /> and has not yet
///     been marked for removal. Whatever else an event adds or modifies on the context is saved
///     in the same transaction.
/// </remarks>
public sealed class EfCoreDeletingContext<TEntity> : EfCoreDeleteContext<TEntity>
    where TEntity : class
{
    private readonly List<ResourceValidationError> _errors = [];

    /// <summary>
    ///     Gets the entity's change tracking entry.
    /// </summary>
    public EntityEntry<TEntity> Entry => Db.Entry(Entity);

    internal IReadOnlyList<ResourceValidationError> Errors => _errors;

    internal bool IsHandled { get; private set; }

    internal EfCoreDeletingContext(DbContext db, TEntity entity, IServiceProvider services)
        : base(db, entity, services) { }

    /// <summary>
    ///     Rejects the delete with an error message.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <exception cref="ArgumentException">
    ///     <paramref name="message" /> is <see langword="null" />, empty or white space.
    /// </exception>
    /// <remarks>
    ///     Nothing is saved, including what the event saved itself.
    /// </remarks>
    public void Fail(string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        _errors.Add(new(null, message));
    }

    /// <summary>
    ///     Skips removing the record, because the event handled the delete itself.
    /// </summary>
    /// <remarks>
    ///     Use this for soft-delete or append-only tombstones, saving through
    ///     <see cref="EfCoreDeleteContext{TEntity}.Db" /> or a service that shares the same
    ///     context. Its saves are part of the delete's transaction.
    /// </remarks>
    public void Handled() => IsHandled = true;
}
