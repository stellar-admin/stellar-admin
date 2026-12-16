namespace StellarAdmin.Resources.Options;

/// <summary>
///     Stores the search settings of a resource.
/// </summary>
public class ResourceSearchOptions
{
    /// <summary>
    ///     Gets the description of what search matches.
    /// </summary>
    /// <value>
    ///     The description, or <see langword="null" /> when no description is set. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? Description { get; internal set; }

    /// <summary>
    ///     Gets the placeholder of the search box.
    /// </summary>
    /// <value>
    ///     The placeholder, or <see langword="null" /> to use the default from
    ///     <see cref="Builders.ResourceIndexLabelsBuilder.SearchPlaceholder" />. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? Placeholder { get; internal set; }

    internal ResourceSearchOptions() { }
}
