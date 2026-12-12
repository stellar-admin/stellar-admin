namespace StellarAdmin.Resources;

/// <summary>
///     Executes a resource-level action that collects form input.
/// </summary>
/// <typeparam name="TInput">The type of the action's input model.</typeparam>
public interface IResourceActionHandler<TInput>
{
    /// <summary>
    ///     Executes the action with the submitted input.
    /// </summary>
    /// <param name="context">The context for the action execution.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>A task that returns the outcome of the action.</returns>
    Task<ResourceActionResult> ExecuteAsync(
        ResourceActionContext<TInput> context,
        CancellationToken cancellationToken = default
    );
}
