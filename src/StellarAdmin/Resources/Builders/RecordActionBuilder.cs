using StellarAdmin.Diagnostics;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Resources.Builders;

/// <summary>
///     Configures a single-record action.
/// </summary>
/// <typeparam name="TResource">The type of the resource.</typeparam>
public sealed class RecordActionBuilder<TResource>
    : ResourceActionBuilderBase<RecordActionBuilder<TResource>>
{
    private readonly Func<
        IServiceProvider,
        RecordActionContext,
        CancellationToken,
        Task<ResourceActionResult>
    > _handler;
    private readonly string _name;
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
        string name,
        Func<
            IServiceProvider,
            RecordActionContext,
            CancellationToken,
            Task<ResourceActionResult>
        > handler,
        ConfigurationSource? source
    )
    {
        _name = name;
        _handler = handler;
        _source = source;
    }

    /// <summary>
    ///     Prompts for confirmation before executing the action.
    /// </summary>
    /// <returns>The builder, so that calls can be chained.</returns>
    public RecordActionBuilder<TResource> Confirm()
    {
        Configure(options => options.Confirmation ??= new());

        return this;
    }

    /// <summary>
    ///     Prompts for confirmation before executing the action and configures the dialog.
    /// </summary>
    /// <param name="configure">A delegate that configures the confirmation dialog.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    public RecordActionBuilder<TResource> Confirm(Action<ActionConfirmationBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        Configure(options => options.Confirmation ??= new());
        configure(new(action => Configure(options => action(options.Confirmation ??= new()))));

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
    public RecordActionBuilder<TResource> VisibleWhen(Func<TResource, bool> predicate)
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
        var options = new RecordActionOptions(_name) { Handler = _handler, Source = _source };
        ApplyTo(options);

        return options;
    }
}
