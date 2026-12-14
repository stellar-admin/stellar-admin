using StellarAdmin.Diagnostics;
using StellarAdmin.UI;
using StellarAdmin.Widgets;

namespace StellarAdmin.Resources.Options;

/// <summary>
///     Stores the configuration of a resource's index page.
/// </summary>
public sealed class ResourceIndexOptions
{
    /// <summary>
    ///     Gets the label of the cancel button on an inline row.
    /// </summary>
    /// <value>
    ///     The text, or <see langword="null" /> to use
    ///     <see cref="ResourceIndexLabelOptions.CancelLabel" />. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? CancelLabel { get; internal set; }

    /// <summary>
    ///     Gets the label of the create button.
    /// </summary>
    /// <value>
    ///     The text, or <see langword="null" /> to use
    ///     <see cref="ResourceIndexLabelOptions.CreateLabel" />. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? CreateLabel { get; internal set; }

    /// <summary>
    ///     Gets the message of the toast shown when a record is added in a new row or saved with
    ///     the add another button.
    /// </summary>
    /// <value>
    ///     The text, or <see langword="null" /> to use
    ///     <see cref="ResourceIndexLabelOptions.CreatedMessage" />. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? CreatedMessage { get; internal set; }

    /// <summary>
    ///     Gets the label of the delete button.
    /// </summary>
    /// <value>
    ///     The text, or <see langword="null" /> to use
    ///     <see cref="ResourceIndexLabelOptions.DeleteLabel" />. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? DeleteLabel { get; internal set; }

    /// <summary>
    ///     Gets the label of the edit link.
    /// </summary>
    /// <value>
    ///     The text, or <see langword="null" /> to use
    ///     <see cref="ResourceIndexLabelOptions.EditLabel" />. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? EditLabel { get; internal set; }

    /// <summary>
    ///     Gets the data layouts, in the order the user can switch between them.
    /// </summary>
    /// <remarks>
    ///     The first data layout is the one the page shows by default.
    /// </remarks>
    public IReadOnlyList<ResourceDataLayoutOptions> Layouts => MutableLayouts;

    /// <summary>
    ///     Gets the description of the toast shown when a saved inline row isn't on the
    ///     reloaded page.
    /// </summary>
    /// <value>
    ///     The text, or <see langword="null" /> to use
    ///     <see cref="ResourceIndexLabelOptions.NotShownMessage" />. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? NotShownMessage { get; internal set; }

    /// <summary>
    ///     Gets the label of the save button on an inline row.
    /// </summary>
    /// <value>
    ///     The text, or <see langword="null" /> to use
    ///     <see cref="ResourceIndexLabelOptions.SaveLabel" />. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? SaveLabel { get; internal set; }

    /// <summary>
    ///     Gets the message of the toast shown when an edited inline row isn't on the
    ///     reloaded page.
    /// </summary>
    /// <value>
    ///     The text, or <see langword="null" /> to use
    ///     <see cref="ResourceIndexLabelOptions.SavedMessage" />. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? SavedMessage { get; internal set; }

    /// <summary>
    ///     Gets the scopes configuration.
    /// </summary>
    /// <value>
    ///     The configuration, or <see langword="null" /> when the list has no scopes. The default
    ///     is <see langword="null" />.
    /// </value>
    public ResourceScopesOptions? Scopes { get; internal set; }

    /// <summary>
    ///     Gets the search configuration.
    /// </summary>
    /// <value>
    ///     The configuration, or <see langword="null" /> when the list can't be searched. The
    ///     default is <see langword="null" />.
    /// </value>
    public ResourceSearchOptions? Search { get; internal set; }

    /// <summary>
    ///     Gets the page title.
    /// </summary>
    /// <value>
    ///     The text, or <see langword="null" /> to use
    ///     <see cref="ResourceIndexLabelOptions.Title" />. The default is <see langword="null" />.
    /// </value>
    public string? Title { get; internal set; }

    /// <summary>
    ///     Gets the label of the view link.
    /// </summary>
    /// <value>
    ///     The text, or <see langword="null" /> to use
    ///     <see cref="ResourceIndexLabelOptions.ViewLabel" />. The default is
    ///     <see langword="null" />.
    /// </value>
    public string? ViewLabel { get; internal set; }

    /// <summary>
    ///     Gets the maximum width of the page container.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the width, or <see langword="null" /> to
    ///     use <see cref="PageContainerWidth.Full" />. The default is <see langword="null" />.
    /// </value>
    public PageContainerWidth? Width { get; internal set; }

    // The cards data layouts, in data layout order
    internal IEnumerable<ResourceCardsDataLayoutOptions> Cards =>
        MutableLayouts.OfType<ResourceCardsDataLayoutOptions>();

    internal List<ResourceDataLayoutOptions> MutableLayouts { get; } = [];

    // The tables that show the resource's own rows, in data layout order. Lookups and references sort by the first
    // one's default sort
    internal IEnumerable<ResourceTableDataLayoutOptions> RecordTables =>
        Tables.Where(table => table.Loader is null);

    // The tables, in data layout order
    internal IEnumerable<ResourceTableDataLayoutOptions> Tables =>
        MutableLayouts.OfType<ResourceTableDataLayoutOptions>();

    // The widgets as configured, then, once checked, those that can be shown
    internal List<WidgetOptions> Widgets { get; } = [];

    // The data layout the page shows for a key, or the first data layout when the key matches none
    internal ResourceDataLayoutOptions? FindLayout(string? key) =>
        MutableLayouts.FirstOrDefault(layout =>
            string.Equals(layout.Key, key, StringComparison.OrdinalIgnoreCase)
        ) ?? MutableLayouts.FirstOrDefault();

    internal void AddCards(string key) =>
        MutableLayouts.Add(new ResourceCardsDataLayoutOptions(key));

    internal void AddPartial(
        string key,
        string partialName,
        ResourceDataLayoutLoader? loader = null
    ) => MutableLayouts.Add(new ResourcePartialDataLayoutOptions(key, partialName, loader));

    // The cards data layout with a key, which its AddCards call has already added
    internal ResourceCardsDataLayoutOptions GetCards(string key) =>
        (ResourceCardsDataLayoutOptions)GetLayout(key);

    // The data layout with a key, which its Add call has already added
    internal ResourceDataLayoutOptions GetLayout(string key) =>
        MutableLayouts.First(layout => layout.Key == key);

    internal ResourceTableDataLayoutOptions GetOrAddTable(string key)
    {
        if (
            MutableLayouts.Find(layout => layout.Key == key) is ResourceTableDataLayoutOptions table
        )
        {
            return table;
        }

        table = new(key);
        MutableLayouts.Add(table);

        return table;
    }
}
