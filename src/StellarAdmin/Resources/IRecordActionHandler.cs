namespace StellarAdmin.Resources;

/// <summary>
///     Executes an action on a single record.
/// </summary>
/// <typeparam name="TResource">The type of the resource.</typeparam>
public interface IRecordActionHandler<TResource>
{
    /// <summary>
    ///     Executes the action for the target record.
    /// </summary>
    /// <param name="context">The context for the action execution.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>A task that returns the outcome of the action.</returns>
    Task<ResourceActionResult> ExecuteAsync(
        RecordActionContext context,
        CancellationToken cancellationToken = default
    );
}
