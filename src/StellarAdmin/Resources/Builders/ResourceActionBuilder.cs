using StellarAdmin.Diagnostics;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Resources.Builders;

/// <summary>
///     Configures a resource-level action.
/// </summary>
public sealed class ResourceActionBuilder : ResourceActionBuilderBase<ResourceActionBuilder>
{
    private readonly Func<
        IServiceProvider,
        ResourceActionContext,
        CancellationToken,
        Task<ResourceActionResult>
    > _handler;
    private readonly string _name;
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
        string name,
        Func<
            IServiceProvider,
            ResourceActionContext,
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
    public ResourceActionBuilder Confirm()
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
    public ResourceActionBuilder Confirm(Action<ActionConfirmationBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        Configure(options => options.Confirmation ??= new());
        configure(new(action => Configure(options => action(options.Confirmation ??= new()))));

        return this;
    }

    internal StandaloneActionOptions Build()
    {
        var options = new StandaloneActionOptions(_name) { Handler = _handler, Source = _source };
        ApplyTo(options);

        return options;
    }
}
