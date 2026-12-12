using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.Diagnostics;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Resources.Builders;

/// <summary>
///     Configures a single-record action that collects form input.
/// </summary>
/// <typeparam name="TResource">The type of the resource.</typeparam>
/// <typeparam name="TInput">The type of the action's input model.</typeparam>
public sealed class RecordActionBuilder<TResource, TInput>
    : ResourceActionBuilderBase<RecordActionBuilder<TResource, TInput>>
{
    private readonly Func<
        IServiceProvider,
        object,
        RecordActionContext,
        CancellationToken,
        Task
    >? _formInitializer;
    private readonly Func<
        IServiceProvider,
        object,
        RecordActionContext,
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
    ///     A bitwise combination of <see cref="RecordActionPlacement" /> values. The default is
    ///     <see cref="RecordActionPlacement.Index" />, <see cref="RecordActionPlacement.View" />
    ///     and <see cref="RecordActionPlacement.Edit" />.
    /// </value>
    public RecordActionPlacement Placement
    {
        set => Configure(options => ((RecordActionOptions)options).Placement = value);
    }

    internal RecordActionBuilder(
        IServiceCollection services,
        string name,
        Func<
            IServiceProvider,
            object,
            RecordActionContext,
            CancellationToken,
            Task<ResourceActionResult>
        > handler,
        Func<
            IServiceProvider,
            object,
            RecordActionContext,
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
    public RecordActionBuilder<TResource, TInput> Form(Action<ActionFormBuilder<TInput>> configure)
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

    /// <summary>
    ///     Shows and permits the action only for records matching a predicate.
    /// </summary>
    /// <param name="predicate">A delegate that returns whether the action is available for a record.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="predicate" /> is <see langword="null" />.
    /// </exception>
    public RecordActionBuilder<TResource, TInput> VisibleWhen(Func<TResource, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);

        Configure(options =>
            ((RecordActionOptions)options).VisibilityPredicate = record =>
                predicate((TResource)record)
        );

        return this;
    }

    internal RecordActionOptions Build()
    {
        var options = new RecordActionOptions(_name)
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
