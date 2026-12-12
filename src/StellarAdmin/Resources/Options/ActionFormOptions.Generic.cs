namespace StellarAdmin.Resources.Options;

/// <summary>
///     Stores the modal form configuration of a custom action for an input model type.
/// </summary>
/// <typeparam name="TInput">The type of the model the action form binds to.</typeparam>
public sealed class ActionFormOptions<TInput> : ActionFormOptions
{
    /// <summary>
    ///     Gets the delegate that creates the form's input model.
    /// </summary>
    /// <value>
    ///     The delegate, or <see langword="null" /> to use the model's parameterless constructor.
    ///     The default is <see langword="null" />.
    /// </value>
    public Func<TInput>? Factory { get; internal set; }

    /// <inheritdoc />
    public override Type ModelType => typeof(TInput);

    internal ActionFormOptions() { }

    /// <summary>
    ///     Creates an input model for the action form.
    /// </summary>
    /// <returns>
    ///     An instance from <see cref="Factory" />, or from the model's parameterless constructor
    ///     when there is no factory.
    /// </returns>
    public TInput CreateInstance() =>
        Factory is { } factory ? factory() : Activator.CreateInstance<TInput>()!;

    internal override object CreateModel() => CreateInstance()!;

    internal override Task<IReadOnlyList<ResourceValidationError>> ValidateAsync<TResource>(
        IServiceProvider services,
        object? resource,
        object model,
        ResourceValidationOperation operation,
        IReadOnlyList<Type> resourceValidatorTypes,
        CancellationToken cancellationToken
    ) =>
        ResourceValidatorRunner.ValidateAsync<TResource, TInput>(
            services,
            resource,
            (TInput)model,
            operation,
            resourceValidatorTypes,
            ValidatorTypes,
            ResourcePropertyName,
            cancellationToken
        );
}
