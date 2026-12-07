using StellarAdmin.UI;

namespace StellarAdmin.Resources.Editors;

/// <summary>
///     Stores the search settings of a select editor.
/// </summary>
public sealed class SelectSearchOptions
{
    /// <summary>
    ///     Gets or sets the message displayed when no choices match the search.
    /// </summary>
    /// <value>
    ///     The message text, or <see langword="null" /> for "No results found.". The default is
    ///     <see langword="null" />.
    /// </value>
    public string? EmptyText { get; set; }

    /// <summary>
    ///     Gets or sets how the search filters choices as the user types.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies how choices are filtered. The default is
    ///     <see cref="SelectFilter.Contains" />.
    /// </value>
    public SelectFilter Filter { get; set; } = SelectFilter.Contains;

    /// <summary>
    ///     Gets or sets the hint text displayed in the search input.
    /// </summary>
    /// <value>
    ///     The hint text, or <see langword="null" /> for "Search...". The default is
    ///     <see langword="null" />.
    /// </value>
    public string? Placeholder { get; set; }
}
