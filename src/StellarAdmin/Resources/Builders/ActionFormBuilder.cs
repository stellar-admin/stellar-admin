using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StellarAdmin.Resources.Options;
using StellarAdmin.UI;

namespace StellarAdmin.Resources.Builders;

/// <summary>
///     Configures the modal form of a custom action.
/// </summary>
/// <typeparam name="TInput">The type of the model the action form binds to.</typeparam>
public sealed class ActionFormBuilder<TInput>
{
    private readonly Action<Action<ActionFormOptions<TInput>>> _configure;
    private readonly IServiceCollection _services;

    /// <summary>
    ///     Sets the cancel button label.
    /// </summary>
    /// <value>
    ///     The label, or <see langword="null" /> to use the default cancel label. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? CancelLabel
    {
        set => _configure(options => options.CancelLabel = value);
    }

    /// <summary>
    ///     Sets the description shown under the dialog title.
    /// </summary>
    /// <value>
    ///     The description, or <see langword="null" /> when none is shown. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? Description
    {
        set => _configure(options => options.Description = value);
    }

    /// <summary>
    ///     Sets the layout of the form's sections.
    /// </summary>
    /// <value>
    ///     The default is the layout set in <see cref="StellarAdminFormsOptions.SectionLayout" />.
    /// </value>
    public FormSectionLayout? SectionLayout
    {
        set => _configure(options => options.SectionLayout = value);
    }

    /// <summary>
    ///     Sets the submit button label.
    /// </summary>
    /// <value>
    ///     The label, or <see langword="null" /> to use the action's label. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? SubmitLabel
    {
        set => _configure(options => options.SubmitLabel = value);
    }

    /// <summary>
    ///     Sets the dialog title.
    /// </summary>
    /// <value>
    ///     The title, or <see langword="null" /> to use the action's label. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? Title
    {
        set => _configure(options => options.Title = value);
    }

    internal ActionFormBuilder(
        IServiceCollection services,
        Action<Action<ActionFormOptions<TInput>>> configure
    )
    {
        _services = services;
        _configure = configure;
    }

    /// <summary>
    ///     Configures the form's fields.
    /// </summary>
    /// <param name="configure">A delegate that adds and configures the fields.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    public ActionFormBuilder<TInput> Fields(Action<ResourceFieldsBuilder<TInput>> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        configure(
            new ResourceFormFieldsBuilder<TInput>(action => _configure(options => action(options)))
        );

        return this;
    }

    /// <summary>
    ///     Sets the function that creates the input model for the action form.
    /// </summary>
    /// <param name="factory">A function that returns a new input model.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="factory" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     Without a factory, the model is created with its parameterless constructor.
    /// </remarks>
    public ActionFormBuilder<TInput> UseFactory(Func<TInput> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);

        _configure(options => options.Factory = factory);

        return this;
    }

    /// <summary>
    ///     Adds a validator that runs before the action handler executes.
    /// </summary>
    /// <typeparam name="TValidator">The type of the validator.</typeparam>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <remarks>
    ///     Registers <typeparamref name="TValidator" /> as a scoped service if it isn't registered
    ///     already.
    /// </remarks>
    public ActionFormBuilder<TInput> UseValidator<TValidator>()
        where TValidator : class, IResourceValidator<TInput>
    {
        _services.TryAddScoped<TValidator>();
        _configure(options => options.ValidatorTypes.Add(typeof(TValidator)));

        return this;
    }
}
