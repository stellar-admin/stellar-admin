namespace StellarAdmin.EntityFrameworkCore;

/// <summary>
///     Runs code when a resource that EF Core loads queries its entities.
/// </summary>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
/// <remarks>
///     Set the delegates, or derive from the class, override its methods, and register the class
///     with <c>UseEvents</c>.
/// </remarks>
public class EfCoreResourceEvents<TEntity>
    where TEntity : class
{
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
            field = value;
        }
    } = (_, _) => Task.CompletedTask;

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
}
