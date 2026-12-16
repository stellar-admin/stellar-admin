using StellarAdmin.Diagnostics;

namespace StellarAdmin.Resources.Options;

/// <summary>
///     Describes a scope on a resource.
/// </summary>
public class ResourceScopeOptions
{
    /// <summary>
    ///     Gets the description of the scope.
    /// </summary>
    /// <value>
    ///     The description, or <see langword="null" /> when no description is set. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? Description { get; internal set; }

    /// <summary>
    ///     Gets the identifier passed to the data source when the scope is selected.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    ///     Gets the label of the scope.
    /// </summary>
    public required string Title { get; init; }

    internal ConfigurationSource? Source { get; set; }

    internal ResourceScopeOptions() { }
}
