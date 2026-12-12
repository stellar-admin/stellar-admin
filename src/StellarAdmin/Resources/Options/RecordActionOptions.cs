namespace StellarAdmin.Resources.Options;

/// <summary>
///     Stores the configuration of a single-record action.
/// </summary>
public sealed class RecordActionOptions : ResourceActionOptions
{
    /// <summary>
    ///     Gets the pages on which the action appears.
    /// </summary>
    /// <value>
    ///     A bitwise combination of <see cref="RecordActionPlacement" /> values. The default is
    ///     <see cref="RecordActionPlacement.Index" />, <see cref="RecordActionPlacement.View" />
    ///     and <see cref="RecordActionPlacement.Edit" />.
    /// </value>
    public RecordActionPlacement Placement { get; internal set; } =
        RecordActionPlacement.Index | RecordActionPlacement.View | RecordActionPlacement.Edit;

    internal Func<
        IServiceProvider,
        object,
        RecordActionContext,
        CancellationToken,
        Task
    >? FormInitializer { get; set; }

    internal Func<
        IServiceProvider,
        RecordActionContext,
        CancellationToken,
        Task<ResourceActionResult>
    >? Handler { get; set; }

    internal Func<
        IServiceProvider,
        object,
        RecordActionContext,
        CancellationToken,
        Task<ResourceActionResult>
    >? InputHandler { get; set; }

    internal Func<object, bool>? VisibilityPredicate { get; set; }

    internal RecordActionOptions(string name)
        : base(name) { }
}
