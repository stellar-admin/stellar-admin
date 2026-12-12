namespace StellarAdmin.Resources;

/// <summary>
///     Populates default values on a resource-level action's input model before its form is shown.
/// </summary>
/// <typeparam name="TInput">The type of the action's input model.</typeparam>
public interface IResourceActionFormInitializer<TInput>
{
    /// <summary>
    ///     Initializes the input model before the action form renders.
    /// </summary>
    /// <param name="context">The context carrying the newly created input model.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>A task that completes when initialization finishes.</returns>
    Task InitializeAsync(
        ResourceActionContext<TInput> context,
        CancellationToken cancellationToken = default
    );
}
