using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Resources;

/// <summary>
///     Runs the registered <see cref="IResourceValidator{TResource}" /> validators for a resource.
/// </summary>
public sealed class ResourceValidator
{
    private readonly IServiceProvider _services;

    internal ResourceValidator(IServiceProvider services) => _services = services;

    /// <summary>
    ///     Validates a record using the validators registered for <typeparamref name="TResource" />.
    /// </summary>
    /// <typeparam name="TResource">The type of the resource to validate.</typeparam>
    /// <param name="record">The record to validate.</param>
    /// <param name="operation">The operation being validated.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>The validation errors reported by the validators.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="record" /> is <see langword="null" />.
    /// </exception>
    public Task<IReadOnlyList<ResourceValidationError>> ValidateAsync<TResource>(
        TResource record,
        ResourceValidationOperation operation,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(record);

        var options = _services.GetRequiredService<IOptions<ResourceOptions<TResource>>>().Value;

        return ResourceValidatorRunner.ValidateAsync<TResource, TResource>(
            _services,
            record,
            record,
            operation,
            options.ValidatorTypes,
            [],
            null,
            cancellationToken
        );
    }
}
