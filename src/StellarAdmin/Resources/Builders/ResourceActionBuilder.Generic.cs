using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.Diagnostics;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Resources.Builders;

/// <summary>
///     Configures a resource-level action that collects form input.
/// </summary>
/// <typeparam name="TInput">The type of the action's input model.</typeparam>
public sealed class ResourceActionBuilder<TInput>
    : ResourceActionBuilderBase<ResourceActionBuilder<TInput>>
{
    private readonly Func<
        IServiceProvider,
        object,
        ResourceActionContext,
        CancellationToken,
        Task
    >? _formInitializer;
    private readonly Func<
        IServiceProvider,
        object,
        ResourceActionContext,
        CancellationToken,
        Task<ResourceActionResult>
    > _handler;
    private readonly string _name;
    private readonly IServiceCollection _services;
    private readonly ConfigurationSource? _source;

    /// <summary>
    ///     Sets the pages on which the action appears.
    /// </summary>
    /// <value>
    ///     A bitwise combination of <see cref="ResourceActionPlacement" /> values. The default is
    ///     <see cref="ResourceActionPlacement.Index" />.
    /// </value>
    public ResourceActionPlacement Placement
    {
        set => Configure(options => ((StandaloneActionOptions)options).Placement = value);
    }

    internal ResourceActionBuilder(
        IServiceCollection services,
        string name,
        Func<
            IServiceProvider,
            object,
            ResourceActionContext,
            CancellationToken,
            Task<ResourceActionResult>
        > handler,
        Func<
            IServiceProvider,
            object,
            ResourceActionContext,
            CancellationToken,
            Task
        >? formInitializer,
        ConfigurationSource? source
    )
    {
        _services = services;
        _name = name;
        _handler = handler;
        _formInitializer = formInitializer;
        _source = source;
    }

    /// <summary>
    ///     Configures the action's modal form.
    /// </summary>
    /// <param name="configure">A delegate that configures the modal form.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    public ResourceActionBuilder<TInput> Form(Action<ActionFormBuilder<TInput>> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        configure(
            new(
                _services,
                action => Configure(options => action((ActionFormOptions<TInput>)options.Form!))
            )
        );

        return this;
    }

    internal StandaloneActionOptions Build()
    {
        var options = new StandaloneActionOptions(_name)
        {
            Form = new ActionFormOptions<TInput> { Source = _source },
            FormInitializer = _formInitializer,
            InputHandler = _handler,
            Source = _source,
        };
        ApplyTo(options);

        return options;
    }
}
