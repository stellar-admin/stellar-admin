namespace StellarAdmin.EntityFrameworkCore;

/// <summary>
///     Runs code when a resource that EF Core manages queries or saves its entities.
/// </summary>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
/// <remarks>
///     Set the delegates, or derive from the class, override its methods, and register the class
///     with <c>UseEvents</c>. Resource-level lifecycle events run across every surface that saves
///     the entity through EF Core, including admin panel forms and MCP writes.
/// </remarks>
public class EfCoreResourceEvents<TEntity>
    where TEntity : class
{
    private EfCoreResourceEventHooks _configuredHooks;

    internal bool HasCreated => HasHook(EfCoreResourceEventHooks.Created);

    internal bool HasCreating => HasHook(EfCoreResourceEventHooks.Creating);

    internal bool HasDeleted => HasHook(EfCoreResourceEventHooks.Deleted);

    internal bool HasDeleting => HasHook(EfCoreResourceEventHooks.Deleting);

    internal bool HasQuerying => HasHook(EfCoreResourceEventHooks.Querying);

    internal bool HasUpdated => HasHook(EfCoreResourceEventHooks.Updated);

    internal bool HasUpdating => HasHook(EfCoreResourceEventHooks.Updating);

    /// <summary>
    ///     Gets or sets the delegate that runs after a new record is saved.
    /// </summary>
    /// <value>
    ///     The delegate. The default does nothing.
    /// </value>
    /// <remarks>
    ///     The record is already saved, so an exception is logged and the operation continues as
    ///     completed.
    /// </remarks>
    public Func<EfCoreEntityContext<TEntity>, CancellationToken, Task> OnCreated
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _configuredHooks |= EfCoreResourceEventHooks.Created;
            field = value;
        }
    } = (_, _) => Task.CompletedTask;

    /// <summary>
    ///     Gets or sets the delegate that runs before a new record is saved.
    /// </summary>
    /// <value>
    ///     The delegate. The default does nothing.
    /// </value>
    /// <remarks>
    ///     The delegate runs inside the transaction of the save with the entity tracked on the
    ///     database context. It can populate server-owned fields, add or update other records on
    ///     the context, reject the save with <c>Fail</c>, or save the record itself and call
    ///     <c>Handled</c>.
    /// </remarks>
    public Func<EfCoreSaveContext<TEntity>, CancellationToken, Task> OnCreating
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _configuredHooks |= EfCoreResourceEventHooks.Creating;
            field = value;
        }
    } = (_, _) => Task.CompletedTask;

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
            _configuredHooks |= EfCoreResourceEventHooks.Deleted;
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
            _configuredHooks |= EfCoreResourceEventHooks.Deleting;
            field = value;
        }
    } = (_, _) => Task.CompletedTask;

    /// <summary>
    ///     Gets or sets the delegate that runs before a query executes.
    /// </summary>
    /// <value>
    ///     The delegate. The default does nothing.
    /// </value>
    /// <remarks>
    ///     Assign <see cref="EfCoreQueryContext{TEntity}.Query" /> to filter, include navigations,
    ///     or otherwise shape the query for index pages, single-record loads, row details, and
    ///     resource references.
    /// </remarks>
    public Func<EfCoreQueryContext<TEntity>, CancellationToken, Task> OnQuerying
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _configuredHooks |= EfCoreResourceEventHooks.Querying;
            field = value;
        }
    } = (_, _) => Task.CompletedTask;

    /// <summary>
    ///     Gets or sets the delegate that runs after an updated record is saved.
    /// </summary>
    /// <value>
    ///     The delegate. The default does nothing.
    /// </value>
    /// <remarks>
    ///     The record is already saved, so an exception is logged and the operation continues as
    ///     completed.
    /// </remarks>
    public Func<EfCoreEntityContext<TEntity>, CancellationToken, Task> OnUpdated
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _configuredHooks |= EfCoreResourceEventHooks.Updated;
            field = value;
        }
    } = (_, _) => Task.CompletedTask;

    /// <summary>
    ///     Gets or sets the delegate that runs before an updated record is saved.
    /// </summary>
    /// <value>
    ///     The delegate. The default does nothing.
    /// </value>
    /// <remarks>
    ///     The delegate runs inside the transaction of the save with the entity tracked on the
    ///     database context. It can enforce entity invariants, add or update other records on the
    ///     context, reject the save with <c>Fail</c>, replace the saved entity with
    ///     <c>ReplaceWith</c>, or save the record itself and call <c>Handled</c>.
    /// </remarks>
    public Func<EfCoreSaveContext<TEntity>, CancellationToken, Task> OnUpdating
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _configuredHooks |= EfCoreResourceEventHooks.Updating;
            field = value;
        }
    } = (_, _) => Task.CompletedTask;

    /// <summary>
    ///     Runs after a new record is saved.
    /// </summary>
    /// <param name="context">The saved record.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>A task that completes when the event has run.</returns>
    public virtual Task CreatedAsync(
        EfCoreEntityContext<TEntity> context,
        CancellationToken cancellationToken
    ) => OnCreated(context, cancellationToken);

    /// <summary>
    ///     Runs before a new record is saved.
    /// </summary>
    /// <param name="context">The record to save.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>A task that completes when the event has run.</returns>
    public virtual Task CreatingAsync(
        EfCoreSaveContext<TEntity> context,
        CancellationToken cancellationToken
    ) => OnCreating(context, cancellationToken);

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

    /// <summary>
    ///     Runs before a query executes.
    /// </summary>
    /// <param name="context">The query context.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>A task that completes when the event has run.</returns>
    public virtual Task QueryingAsync(
        EfCoreQueryContext<TEntity> context,
        CancellationToken cancellationToken
    ) => OnQuerying(context, cancellationToken);

    /// <summary>
    ///     Runs after an updated record is saved.
    /// </summary>
    /// <param name="context">The saved record.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>A task that completes when the event has run.</returns>
    public virtual Task UpdatedAsync(
        EfCoreEntityContext<TEntity> context,
        CancellationToken cancellationToken
    ) => OnUpdated(context, cancellationToken);

    /// <summary>
    ///     Runs before an updated record is saved.
    /// </summary>
    /// <param name="context">The record to save.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>A task that completes when the event has run.</returns>
    public virtual Task UpdatingAsync(
        EfCoreSaveContext<TEntity> context,
        CancellationToken cancellationToken
    ) => OnUpdating(context, cancellationToken);

    private bool HasHook(EfCoreResourceEventHooks hook) =>
        (
            (
                _configuredHooks
                | EfCoreResourceEventHookDetector.GetOverriddenHooks<TEntity>(GetType())
            ) & hook
        ) != 0;
}
