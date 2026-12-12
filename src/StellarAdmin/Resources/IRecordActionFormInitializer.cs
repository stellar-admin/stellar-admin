namespace StellarAdmin.Resources;

/// <summary>
///     Populates default values on a record action's input model before its form is shown.
/// </summary>
/// <typeparam name="TResource">The type of the resource.</typeparam>
/// <typeparam name="TInput">The type of the action's input model.</typeparam>
public interface IRecordActionFormInitializer<TResource, TInput>
{
    /// <summary>
    ///     Initializes the input model for the target record before the action form renders.
    /// </summary>
    /// <param name="context">The context carrying the record key and newly created input model.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>A task that completes when initialization finishes.</returns>
    Task InitializeAsync(
        RecordActionContext<TInput> context,
        CancellationToken cancellationToken = default
    );
}
