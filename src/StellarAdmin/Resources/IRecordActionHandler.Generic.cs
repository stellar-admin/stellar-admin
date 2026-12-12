namespace StellarAdmin.Resources;

/// <summary>
///     Executes an action on a single record that collects form input.
/// </summary>
/// <typeparam name="TResource">The type of the resource.</typeparam>
/// <typeparam name="TInput">The type of the action's input model.</typeparam>
public interface IRecordActionHandler<TResource, TInput>
{
    /// <summary>
    ///     Executes the action for the target record with the submitted input.
    /// </summary>
    /// <param name="context">The context for the action execution.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>A task that returns the outcome of the action.</returns>
    Task<ResourceActionResult> ExecuteAsync(
        RecordActionContext<TInput> context,
        CancellationToken cancellationToken = default
    );
}
