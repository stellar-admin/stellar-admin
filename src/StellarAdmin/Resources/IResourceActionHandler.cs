namespace StellarAdmin.Resources;

/// <summary>
///     Executes a resource-level action.
/// </summary>
public interface IResourceActionHandler
{
    /// <summary>
    ///     Executes the action.
    /// </summary>
    /// <param name="context">The context for the action execution.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>A task that returns the outcome of the action.</returns>
    Task<ResourceActionResult> ExecuteAsync(
        ResourceActionContext context,
        CancellationToken cancellationToken = default
    );
}
