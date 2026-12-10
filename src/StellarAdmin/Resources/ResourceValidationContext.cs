using System.Linq.Expressions;

namespace StellarAdmin.Resources;

/// <summary>
///     Provides the resource that a create or edit form is about to save, and collects validation
///     errors for it.
/// </summary>
/// <typeparam name="TResource">The type of the resource or form model being validated.</typeparam>
public sealed class ResourceValidationContext<TResource>
{
    private readonly List<ResourceValidationError> _errors = [];

    /// <summary>
    ///     Gets the validation errors recorded on this context.
    /// </summary>
    public IReadOnlyList<ResourceValidationError> Errors => _errors;

    /// <summary>
    ///     Gets the form operation being validated.
    /// </summary>
    public ResourceValidationOperation Operation { get; }

    /// <summary>
    ///     Gets the resource or form model being validated.
    /// </summary>
    public TResource Resource { get; }

    /// <summary>
    ///     Gets the request's service provider.
    /// </summary>
    public IServiceProvider Services { get; }

    /// <summary>
    ///     Initializes a new instance of the <see cref="ResourceValidationContext{TResource}" />
    ///     class.
    /// </summary>
    /// <param name="resource">The resource or form model being validated.</param>
    /// <param name="operation">The form operation being validated.</param>
    /// <param name="services">The request's service provider.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="resource" /> or <paramref name="services" /> is <see langword="null" />.
    /// </exception>
    public ResourceValidationContext(
        TResource resource,
        ResourceValidationOperation operation,
        IServiceProvider services
    )
    {
        ArgumentNullException.ThrowIfNull(resource);
        ArgumentNullException.ThrowIfNull(services);

        Resource = resource;
        Operation = operation;
        Services = services;
    }

    /// <summary>
    ///     Records a validation error for the whole form.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <exception cref="ArgumentException">
    ///     <paramref name="message" /> is <see langword="null" />, empty or white space.
    /// </exception>
    public void Fail(string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        _errors.Add(new(null, message));
    }

    /// <summary>
    ///     Records a validation error on a field identified by its property path.
    /// </summary>
    /// <param name="fieldName">
    ///     The property path of the field on the resource, such as <c>Domain</c> or
    ///     <c>Address.City</c>, or <see langword="null" /> or white space for an error on the whole
    ///     form.
    /// </param>
    /// <param name="message">The error message.</param>
    /// <exception cref="ArgumentException">
    ///     <paramref name="message" /> is <see langword="null" />, empty or white space.
    /// </exception>
    /// <remarks>
    ///     An error on a property that the form has no field for is shown for the whole form.
    /// </remarks>
    public void Fail(string? fieldName, string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        _errors.Add(new(string.IsNullOrWhiteSpace(fieldName) ? null : fieldName.Trim(), message));
    }

    /// <summary>
    ///     Records a validation error on a field.
    /// </summary>
    /// <typeparam name="TValue">The type of the field's value.</typeparam>
    /// <param name="field">An expression that selects the field's property on the resource.</param>
    /// <param name="message">The error message.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="field" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    ///     <paramref name="field" /> isn't a property path of the resource, or
    ///     <paramref name="message" /> is <see langword="null" />, empty or white space.
    /// </exception>
    /// <remarks>
    ///     An error on a property that the form has no field for is shown for the whole form.
    /// </remarks>
    public void Fail<TValue>(Expression<Func<TResource, TValue>> field, string message)
    {
        ArgumentNullException.ThrowIfNull(field);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        var path =
            ResourcePropertyPath.GetProperties(field)
            ?? throw new ArgumentException(
                $"`{field}` isn't a property path of `{typeof(TResource).Name}`.",
                nameof(field)
            );
        _errors.Add(new(ResourcePropertyPath.GetName(path), message));
    }
}
