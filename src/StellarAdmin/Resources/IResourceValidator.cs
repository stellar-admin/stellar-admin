namespace StellarAdmin.Resources;

/// <summary>
///     Validates a resource or form model before a create or edit form saves it.
/// </summary>
/// <typeparam name="TResource">The type of the resource or form model to validate.</typeparam>
/// <remarks>
///     Validators registered in dependency injection as
///     <see cref="IResourceValidator{TResource}" /> run automatically on create and edit forms.
///     Register a validator for a single resource or form with <c>UseValidator</c>.
/// </remarks>
public interface IResourceValidator<TResource>
{
    /// <summary>
    ///     Validates the resource in <paramref name="context" /> and records any errors on it.
    /// </summary>
    /// <param name="context">
    ///     The validation context, which holds the resource, the operation, and the request's
    ///     services.
    /// </param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>A task that completes when validation finishes.</returns>
    Task ValidateAsync(
        ResourceValidationContext<TResource> context,
        CancellationToken cancellationToken = default
    );
}
