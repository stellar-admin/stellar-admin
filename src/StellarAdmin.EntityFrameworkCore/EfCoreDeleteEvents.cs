namespace StellarAdmin.EntityFrameworkCore;

/// <summary>
///     Runs code when a resource that EF Core saves deletes a record.
/// </summary>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
/// <remarks>
///     Set the delegates, or derive from the class, override its methods, and register the class
///     with <c>UseEvents</c>.
/// </remarks>
public class EfCoreDeleteEvents<TEntity>
    where TEntity : class
{
    /// <summary>
    ///     Gets or sets the delegate that runs after a record is deleted.
    /// </summary>
    /// <value>
    ///     The delegate. The default does nothing.
    /// </value>
    /// <remarks>
    ///     The delete is already committed, so an exception is logged and the delete continues as
    ///     completed.
    /// </remarks>
    public Func<EfCoreDeleteContext<TEntity>, CancellationToken, Task> OnDeleted
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            field = value;
        }
    } = (_, _) => Task.CompletedTask;

    /// <summary>
    ///     Gets or sets the delegate that runs before a record is deleted.
    /// </summary>
    /// <value>
    ///     The delegate. The default does nothing.
    /// </value>
    /// <remarks>
    ///     The delegate runs inside the transaction of the delete with the entity tracked on the
    ///     database context. It can add or update other records on the context, reject the delete
    ///     with <c>Fail</c>, or perform a soft-delete or tombstone insert itself and call
    ///     <c>Handled</c>.
    /// </remarks>
    public Func<EfCoreDeletingContext<TEntity>, CancellationToken, Task> OnDeleting
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            field = value;
        }
    } = (_, _) => Task.CompletedTask;

    /// <summary>
    ///     Runs after a record is deleted.
    /// </summary>
    /// <param name="context">The deleted record.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>A task that completes when the event has run.</returns>
    public virtual Task DeletedAsync(
        EfCoreDeleteContext<TEntity> context,
        CancellationToken cancellationToken
    ) => OnDeleted(context, cancellationToken);

    /// <summary>
    ///     Runs before a record is deleted.
    /// </summary>
    /// <param name="context">The record to delete.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>A task that completes when the event has run.</returns>
    public virtual Task DeletingAsync(
        EfCoreDeletingContext<TEntity> context,
        CancellationToken cancellationToken
    ) => OnDeleting(context, cancellationToken);
}
