namespace StellarAdmin.Resources.Options;

/// <summary>
///     Stores the configuration of a resource-level action.
/// </summary>
public sealed class StandaloneActionOptions : ResourceActionOptions
{
    /// <summary>
    ///     Gets the pages on which the action appears.
    /// </summary>
    /// <value>
    ///     A bitwise combination of <see cref="ResourceActionPlacement" /> values. The default is
    ///     <see cref="ResourceActionPlacement.Index" />.
    /// </value>
    public ResourceActionPlacement Placement { get; internal set; } = ResourceActionPlacement.Index;

    internal Func<
        IServiceProvider,
        object,
        ResourceActionContext,
        CancellationToken,
        Task
    >? FormInitializer { get; set; }

    internal Func<
        IServiceProvider,
        ResourceActionContext,
        CancellationToken,
        Task<ResourceActionResult>
    >? Handler { get; set; }

    internal Func<
        IServiceProvider,
        object,
        ResourceActionContext,
        CancellationToken,
        Task<ResourceActionResult>
    >? InputHandler { get; set; }

    internal StandaloneActionOptions(string name)
        : base(name) { }
}
