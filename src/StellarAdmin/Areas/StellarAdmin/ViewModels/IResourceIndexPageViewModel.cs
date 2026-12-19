using System.Collections;
using StellarAdmin.Resources.Options;
using StellarAdmin.UI;

namespace StellarAdmin.Areas.StellarAdmin.ViewModels;

/// <summary>
///     Represents the model of an index page, without the resource type.
/// </summary>
/// <remarks>
///     Use it as the <c>@model</c> of an index view that you override for every resource. To
///     override one resource's index view, use
///     <see cref="ResourceIndexPageViewModel{TResource}" />.
/// </remarks>
public interface IResourceIndexPageViewModel
{
    /// <summary>
    ///     Gets the custom resource actions shown in the index page header.
    /// </summary>
    IReadOnlyList<ResourceActionViewModel> Actions { get; }

    /// <summary>
    ///     Gets a value that indicates whether the resource has a create page.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the resource has a create page; otherwise,
    ///     <see langword="false" />.
    /// </value>
    bool CanCreate { get; }

    /// <summary>
    ///     Gets a value that indicates whether the resource has an edit page.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the resource has an edit page; otherwise,
    ///     <see langword="false" />.
    /// </value>
    bool CanEdit { get; }

    /// <summary>
    ///     Gets a value that indicates whether the resource has a view page.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the resource has a view page; otherwise,
    ///     <see langword="false" />.
    /// </value>
    bool CanView { get; }

    /// <summary>
    ///     Gets the columns of the grid, in display order.
    /// </summary>
    IReadOnlyList<DataGridColumnOptions> Columns { get; }

    /// <summary>
    ///     Gets the label of the create button.
    /// </summary>
    string CreateLabel { get; }

    /// <summary>
    ///     Gets the delete confirmation dialog, or <see langword="null" /> when records can't be
    ///     deleted.
    /// </summary>
    ResourceIndexDeleteDialogViewModel? Delete { get; }

    /// <summary>
    ///     Gets the label of the delete button.
    /// </summary>
    string? DeleteLabel { get; }

    /// <summary>
    ///     Gets the label of the edit link.
    /// </summary>
    string? EditLabel { get; }

    /// <summary>
    ///     Gets a value that indicates whether the row actions column is frozen at the end edge.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the row actions column is frozen; otherwise,
    ///     <see langword="false" />.
    /// </value>
    bool FreezeRowActions { get; }

    /// <summary>
    ///     Gets how frozen columns are visually separated from scrolling columns, or
    ///     <see langword="null" /> to use the application default.
    /// </summary>
    DataGridFrozenEmphasis? FrozenEmphasis { get; }

    /// <summary>
    ///     Gets a value that indicates whether rows may display custom record actions.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if custom record actions are enabled and authorized for the
    ///     index; otherwise, <see langword="false" />.
    /// </value>
    bool HasRecordActions { get; }

    /// <summary>
    ///     Gets the settings of the inline rows, or <see langword="null" /> when records are
    ///     neither edited nor created inline.
    /// </summary>
    ResourceIndexInlineRowsViewModel? InlineRows { get; }

    /// <summary>
    ///     Gets the rows on the current page: the records, or the items a table's handler loads.
    /// </summary>
    IEnumerable Items { get; }

    /// <summary>
    ///     Gets the segments of the data layout switcher, which is empty when the index has one
    ///     data layout.
    /// </summary>
    IReadOnlyList<ResourceIndexDataLayoutViewModel> Layouts { get; }

    /// <summary>
    ///     Gets the paging controls, or <see langword="null" /> when paging is turned off.
    /// </summary>
    ResourceIndexPagingViewModel? Paging { get; }

    /// <summary>
    ///     Gets the partial view that renders the shown data layout, or <see langword="null" />
    ///     when the data layout is a table.
    /// </summary>
    ResourceIndexPartialDataLayoutViewModel? PartialLayout { get; }

    /// <summary>
    ///     Gets the index settings that the query string supplies.
    /// </summary>
    ResourceIndexQuery Query { get; }

    /// <summary>
    ///     Gets the row details settings, or <see langword="null" /> when rows don't expand.
    /// </summary>
    ResourceRowDetailsOptions? RowDetails { get; }

    /// <summary>
    ///     Gets a value that indicates whether only the grid's rows are rendered.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the request renders only the grid's rows, such as after an
    ///     inline save; otherwise, <see langword="false" />.
    /// </value>
    bool RowsOnly { get; }

    /// <summary>
    ///     Gets the scopes, or an empty list when the resource has no scopes.
    /// </summary>
    IReadOnlyList<ResourceIndexScopeViewModel> Scopes { get; }

    /// <summary>
    ///     Gets the search box, or <see langword="null" /> when search is turned off.
    /// </summary>
    ResourceIndexSearchViewModel? Search { get; }

    /// <summary>
    ///     Gets the sort order of the list, or <see langword="null" /> when the list is unsorted.
    /// </summary>
    ResourceIndexSortViewModel? Sort { get; }

    /// <summary>
    ///     Gets the page title.
    /// </summary>
    string Title { get; }

    /// <summary>
    ///     Gets the label of the view link.
    /// </summary>
    string? ViewLabel { get; }

    /// <summary>
    ///     Gets the maximum width of the page container, or <see langword="null" /> to use the
    ///     default.
    /// </summary>
    PageContainerWidth? Width { get; }

    /// <summary>
    ///     Returns the key of a row's record, for use in links.
    /// </summary>
    /// <param name="resource">The row.</param>
    /// <returns>
    ///     The key of the record, or <see langword="null" /> when a row that a table's handler loads
    ///     isn't a record.
    /// </returns>
    string? GetKey(object resource);

    /// <summary>
    ///     Returns the visible custom record actions for a row's record.
    /// </summary>
    /// <param name="resource">The row.</param>
    /// <returns>
    ///     The custom record actions visible for the record, or an empty list when none apply.
    /// </returns>
    IReadOnlyList<ResourceActionViewModel> GetRecordActions(object resource);

    /// <summary>
    ///     Returns the URL of the view page that a row links to.
    /// </summary>
    /// <param name="resource">The row.</param>
    /// <returns>
    ///     The URL of the resource's view page, or of another resource's for a table that links to
    ///     one; or <see langword="null" /> when the row has no view link.
    /// </returns>
    string? GetViewUrl(object resource);
}
