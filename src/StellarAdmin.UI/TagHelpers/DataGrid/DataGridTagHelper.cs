using System.Collections;
using System.Globalization;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a data grid of items, with columns declared by <c>sa-data-grid-column</c> children.
/// </summary>
/// <remarks>
///     <para>
///         The grid renders as a card. Add an <c>sa-data-grid-pager</c> for paging links, an
///         <c>sa-data-grid-sort</c> for sort links on sortable columns, an
///         <c>sa-data-grid-selection</c> for a row selection column and an
///         <c>sa-data-grid-add-row</c> for a row with a button that adds an item.
///     </para>
///     <para>
///         The grid renders the items it is given. Querying, sorting and paging the data is up to
///         the application.
///     </para>
/// </remarks>
[HtmlTargetElement("sa-data-grid")]
public sealed class DataGridTagHelper : StellarAdminTagHelperBase
{
    private readonly IconOptions _iconOptions;
    private readonly StellarAdminDataGridOptions _dataGridOptions;

    /// <summary>
    ///     Initializes a new instance of the <see cref="DataGridTagHelper" /> class.
    /// </summary>
    /// <param name="htmlGenerator">The generator that renders the selection checkboxes.</param>
    /// <param name="iconOptions">The icon options that supply the icons of the grid's controls.</param>
    /// <param name="dataGridOptions">The application's data grid defaults.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="htmlGenerator" /> or <paramref name="iconOptions" /> is
    ///     <see langword="null" />.
    /// </exception>
    public DataGridTagHelper(
        IHtmlGenerator htmlGenerator,
        IOptions<IconOptions> iconOptions,
        IOptions<StellarAdminDataGridOptions>? dataGridOptions = null
    )
    {
        ArgumentNullException.ThrowIfNull(htmlGenerator);
        ArgumentNullException.ThrowIfNull(iconOptions);
        _iconOptions = iconOptions.Value;
        _dataGridOptions = dataGridOptions?.Value ?? new StellarAdminDataGridOptions();
    }

    /// <summary>
    ///     Gets or sets the context of the executing view.
    /// </summary>
    [HtmlAttributeNotBound]
    [ViewContext]
    public required ViewContext ViewContext { get; set; }

    /// <summary>
    ///     Gets or sets the items to render, one row per item.
    /// </summary>
    /// <remarks>
    ///     When paging, pass only the items of the current page.
    /// </remarks>
    [HtmlAttributeName("items")]
    public IEnumerable? Items { get; set; }

    /// <summary>
    ///     Gets or sets the name of the item property that identifies a row.
    /// </summary>
    /// <remarks>
    ///     Row selection, edit mode and expanded row details require it. A row that is replaced in
    ///     the page keeps its selection and expanded details.
    /// </remarks>
    [HtmlAttributeName("key-field")]
    public string? KeyField { get; set; }

    /// <summary>
    ///     Gets or sets the keys of the rows to render in edit mode.
    /// </summary>
    /// <remarks>
    ///     Requires <c>key-field</c>. An editing row renders its columns' edit templates.
    /// </remarks>
    [HtmlAttributeName("editing-keys")]
    public IEnumerable? EditingKeys { get; set; }

    /// <summary>
    ///     Gets or sets how frozen columns are visually separated from scrolling columns.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the emphasis. When omitted, the default
    ///     from <see cref="StellarAdminDataGridOptions.FrozenEmphasis" /> is used.
    /// </value>
    [HtmlAttributeName("frozen-emphasis")]
    public DataGridFrozenEmphasis? FrozenEmphasis { get; set; }

    /// <summary>
    ///     Gets or sets a new item to render in edit mode above the other rows.
    /// </summary>
    /// <remarks>
    ///     Requires <c>key-field</c>. The row has the key <c>new</c>. Its columns without an edit
    ///     template are empty.
    /// </remarks>
    [HtmlAttributeName("new-item")]
    public object? NewItem { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether only the rows are rendered.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if only the rows render, without the grid, its table and its
    ///     header; otherwise, <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    /// <remarks>
    ///     Use it for a response that replaces rows in the page. A row in edit mode renders
    ///     without its details row.
    /// </remarks>
    [HtmlAttributeName("rows-only")]
    public bool? RowsOnly { get; set; }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">
    ///     <see cref="EditingKeys" /> or <see cref="NewItem" /> is set without
    ///     <see cref="KeyField" />, or a column is sortable and the grid has no
    ///     <c>sa-data-grid-sort</c>.
    /// </exception>
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        // Razor writes a null expression bound to a string attribute as an empty string.
        KeyField = string.IsNullOrEmpty(KeyField) ? null : KeyField;

        if ((EditingKeys is not null || NewItem is not null) && KeyField is null)
        {
            throw new InvalidOperationException(
                "<sa-data-grid> requires the key-field attribute when editing-keys or new-item "
                    + "is set."
            );
        }

        // Ensures we work with a list which has better performance that an enumerable
        var items = Items?.Cast<object?>().ToList() ?? [];

        // Set contexts
        var gridContext = new DataGridContext
        {
            ItemType = (NewItem ?? items.Find(item => item is not null))?.GetType(),
            KeyField = KeyField,
        };
        SetContext(context, gridContext);
        var idDiscriminator = new UniqueIdDiscriminator();
        SetContext(context, idDiscriminator);

        // Collect pass (CurrentRow is null): columns register their definitions and produce
        // no output.
        await output.GetChildContentAsync(useCachedResult: false);

        var renderPlan = ComputeRenderPlan(gridContext);

        if (RowsOnly ?? false)
        {
            output.TagName = null;
            output.Content.SetHtmlContent(
                await RenderRows(context, output, gridContext, renderPlan, items, idDiscriminator)
            );
            return;
        }

        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("data-slot", "data-grid");
        // The grid rides the card chassis: sa-card supplies the themed panel (surface,
        // ring/shadow, --card-spacing) and sa-data-grid neutralizes the card's padding so
        // the table bleeds to the panel edges.
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-data-grid", "sa-card", output.GetUserSuppliedClass())
        );

        var tableBuilder = new TagBuilder("table");
        tableBuilder.Attributes.Add("data-slot", "table");
        tableBuilder.Attributes.Add("class", "sa-table");
        if (renderPlan.HasAnyFrozen)
        {
            tableBuilder.Attributes.Add("data-has-frozen", "");
        }

        // Render table header
        tableBuilder.InnerHtml.AppendHtml(await RenderHeader(context, gridContext, renderPlan));

        // Render table body (rows)
        tableBuilder.InnerHtml.AppendHtml(
            await RenderBody(context, output, gridContext, renderPlan, items, idDiscriminator)
        );

        // Place table inside a container
        var containerBuilder = new TagBuilder("div");
        containerBuilder.Attributes.Add("data-slot", "table-container");
        containerBuilder.Attributes.Add("class", "sa-table-container");
        if (renderPlan.HasAnyFrozen)
        {
            var effectiveEmphasis = FrozenEmphasis ?? _dataGridOptions.FrozenEmphasis;
            containerBuilder.Attributes.Add(
                "data-frozen-emphasis",
                effectiveEmphasis.GetDataAttributeText()
            );
        }
        containerBuilder.InnerHtml.AppendHtml(tableBuilder);

        // Places the table inside the table web component, which adds the row selection, row
        // details, editing and frozen column behaviors
        var selection = gridContext.Selection;
        var rowDetail = gridContext.RowDetail;
        var editing = gridContext.Columns.Any(column => column.HasEditTemplate);
        if (selection is not null || rowDetail is not null || editing || renderPlan.HasAnyFrozen)
        {
            var tableElementBuilder = new TagBuilder("ui-sa-table");
            foreach (
                var (name, value) in TableElementRendering.GetAttributes(
                    selection is not null,
                    rowDetail?.Settings,
                    editing,
                    renderPlan.HasAnyFrozen
                )
            )
            {
                tableElementBuilder.Attributes[name] = value;
            }
            if (selection?.Id is not null)
            {
                tableElementBuilder.Attributes["id"] = selection.Id;
            }
            if (selection?.CssClass is not null)
            {
                tableElementBuilder.AddCssClass(selection.CssClass);
            }
            tableElementBuilder.InnerHtml.AppendHtml(containerBuilder);
            output.Content.AppendHtml(tableElementBuilder);
            ModuleScript.AppendOnce(output, ViewContext, "table.js");
        }
        else
        {
            output.Content.AppendHtml(containerBuilder);
        }

        // If we have a pager, add a footer with the rendered pager
        if (gridContext.PagerContent is not null)
        {
            // The card-footer slot and class make the footer inherit the theme's card
            // footer treatment (background, horizontal padding, bottom rounding).
            var footerBuilder = new TagBuilder("div");
            footerBuilder.Attributes.Add("data-slot", "card-footer");
            footerBuilder.Attributes.Add(
                "class",
                JoinCssClasses("sa-card-footer", "sa-data-grid-footer")
            );
            footerBuilder.InnerHtml.AppendHtml(gridContext.PagerContent);
            output.Content.AppendHtml(footerBuilder);
        }
    }

    private async Task<IHtmlContent> RenderHeader(
        TagHelperContext context,
        DataGridContext gridContext,
        ColumnRenderPlan renderPlan
    )
    {
        var columns = renderPlan.ColumnOrder.Select(index => gridContext.Columns[index]).ToList();
        var groupPaths = columns.Select(column => GetGroupPath(column.Group)).ToList();
        var rowCount = 1 + groupPaths.Select(path => path.Count).DefaultIfEmpty(0).Max();
        var lastIndex = GetColumnCount(gridContext) - 1;

        var headerRows = new TagBuilder[rowCount];
        for (var level = 0; level < rowCount; level++)
        {
            headerRows[level] = new TagBuilder("tr");
            headerRows[level].Attributes.Add("data-slot", "table-row");
            headerRows[level].Attributes.Add("class", "sa-table-row");
        }

        var index = 0;
        if (gridContext.Selection is not null)
        {
            var selectAllHeadBuilder = new TagBuilder("th");
            selectAllHeadBuilder.Attributes.Add("data-slot", "table-head");
            selectAllHeadBuilder.Attributes.Add("class", "sa-table-head");
            selectAllHeadBuilder.Attributes.Add("style", "width: 3rem");
            if (renderPlan.HasStartFrozen)
            {
                selectAllHeadBuilder.Attributes.Add("data-freeze", "start");
            }
            if (renderPlan.HasAnyFrozen)
            {
                selectAllHeadBuilder.Attributes.Add("data-header-bottom", "");
            }
            selectAllHeadBuilder.InnerHtml.AppendHtml(
                RenderCheckbox(
                    ariaLabel: "Select all rows",
                    rowSelect: false,
                    value: null,
                    name: null
                )
            );
            SetHeadSpan(selectAllHeadBuilder, rowCount, index, index, lastIndex);
            headerRows[0].InnerHtml.AppendHtml(selectAllHeadBuilder);
            index++;
        }

        if (gridContext.RowDetail is { Toggle: DataGridRowDetailToggle.Start })
        {
            var toggleHeadBuilder = RenderToggleCell(
                "th",
                "table-head",
                "sa-table-head",
                all: true
            );
            if (renderPlan.HasStartFrozen)
            {
                toggleHeadBuilder.Attributes.Add("data-freeze", "start");
            }
            if (renderPlan.HasAnyFrozen)
            {
                toggleHeadBuilder.Attributes.Add("data-header-bottom", "");
            }
            SetHeadSpan(toggleHeadBuilder, rowCount, index, index, lastIndex);
            headerRows[0].InnerHtml.AppendHtml(toggleHeadBuilder);
            index++;
        }

        for (var i = 0; i < columns.Count; i++, index++)
        {
            var column = columns[i];
            var groupPath = groupPaths[i];

            // A group's head goes before its first column.
            for (var level = 0; level < groupPath.Count; level++)
            {
                var group = groupPath[level];
                if (i > 0 && groupPaths[i - 1].ElementAtOrDefault(level) == group)
                {
                    continue;
                }

                var span = 1;
                while (
                    i + span < columns.Count
                    && groupPaths[i + span].ElementAtOrDefault(level) == group
                )
                {
                    span++;
                }

                var groupHeadBuilder = new TagBuilder("th");
                groupHeadBuilder.Attributes.Add("data-slot", "table-head");
                groupHeadBuilder.Attributes.Add(
                    "class",
                    JoinCssClasses("sa-table-head", group.CssClass)
                );
                groupHeadBuilder.Attributes.Add("scope", "colgroup");
                if (span > 1)
                {
                    groupHeadBuilder.Attributes.Add(
                        "colspan",
                        span.ToString(CultureInfo.InvariantCulture)
                    );
                }
                if (group.Align != DataGridColumnGroupAlign.Center)
                {
                    groupHeadBuilder.Attributes.Add(
                        "data-align",
                        group.Align.GetDataAttributeText()
                    );
                }
                if (group.Freeze != DataGridColumnFreeze.None)
                {
                    groupHeadBuilder.Attributes.Add(
                        "data-freeze",
                        group.Freeze.GetDataAttributeText()
                    );
                    if (
                        group.Freeze == DataGridColumnFreeze.Start
                        && i + span - 1 == renderPlan.LastStartRenderIndex
                    )
                    {
                        groupHeadBuilder.Attributes.Add("data-freeze-edge", "start");
                    }
                    else if (
                        group.Freeze == DataGridColumnFreeze.End
                        && i == renderPlan.FirstEndRenderIndex
                    )
                    {
                        groupHeadBuilder.Attributes.Add("data-freeze-edge", "end");
                    }
                }
                SetHeadSpan(groupHeadBuilder, 1, index, index + span - 1, lastIndex);
                if (group.Title is not null)
                {
                    groupHeadBuilder.InnerHtml.Append(group.Title);
                }
                headerRows[level].InnerHtml.AppendHtml(groupHeadBuilder);
            }

            var headBuilder = new TagBuilder("th");
            headBuilder.Attributes.Add("data-slot", "table-head");
            headBuilder.Attributes.Add("class", JoinCssClasses("sa-table-head", column.CssClass));
            if (column.Align != DataGridColumnAlign.Start)
            {
                headBuilder.Attributes.Add("data-align", column.Align.GetDataAttributeText());
            }
            ApplyFreezeAttributes(headBuilder, column.Freeze, i, renderPlan);
            if (renderPlan.HasAnyFrozen)
            {
                headBuilder.Attributes.Add("data-header-bottom", "");
            }
            SetHeadSpan(headBuilder, rowCount - groupPath.Count, index, index, lastIndex);

            var headerContent = new HtmlContentBuilder();
            if (column.HeaderHtml is not null)
            {
                headerContent.AppendHtml(column.HeaderHtml);
            }
            else if (column.Title is not null)
            {
                headerContent.Append(column.Title);
            }

            if (column is { Sortable: true, SortField: { } sortField })
            {
                var sort =
                    gridContext.Sort
                    ?? throw new InvalidOperationException(
                        "A sortable <sa-data-grid-column> requires an <sa-data-grid-sort> "
                            + "child on the grid declaring the sort URL."
                    );

                if (sort.GetActiveDirection(sortField) is { } activeDirection)
                {
                    headBuilder.Attributes.Add(
                        "aria-sort",
                        activeDirection == DataGridSortDirection.Ascending
                            ? "ascending"
                            : "descending"
                    );
                }

                headBuilder.InnerHtml.AppendHtml(
                    await sort.RenderSortLink(context, sortField, headerContent)
                );
            }
            else
            {
                headBuilder.InnerHtml.AppendHtml(headerContent);
            }

            headerRows[groupPath.Count].InnerHtml.AppendHtml(headBuilder);
        }

        if (gridContext.RowDetail is { Toggle: DataGridRowDetailToggle.End })
        {
            var toggleHeadBuilder = RenderToggleCell(
                "th",
                "table-head",
                "sa-table-head",
                all: true
            );
            if (renderPlan.HasEndFrozen)
            {
                toggleHeadBuilder.Attributes.Add("data-freeze", "end");
            }
            if (renderPlan.HasAnyFrozen)
            {
                toggleHeadBuilder.Attributes.Add("data-header-bottom", "");
            }
            SetHeadSpan(toggleHeadBuilder, rowCount, index, index, lastIndex);
            headerRows[0].InnerHtml.AppendHtml(toggleHeadBuilder);
        }

        var headerBuilder = new TagBuilder("thead");
        headerBuilder.Attributes.Add("data-slot", "table-header");
        headerBuilder.Attributes.Add("class", "sa-table-header");
        foreach (var headerRow in headerRows)
        {
            headerBuilder.InnerHtml.AppendHtml(headerRow);
        }

        return headerBuilder;
    }

    private static List<DataGridColumnGroup> GetGroupPath(DataGridColumnGroup? group)
    {
        var path = new List<DataGridColumnGroup>();
        for (; group is not null; group = group.Parent)
        {
            path.Insert(0, group);
        }

        return path;
    }

    private static void SetHeadSpan(
        TagBuilder headBuilder,
        int rowSpan,
        int startIndex,
        int endIndex,
        int lastIndex
    )
    {
        if (rowSpan > 1)
        {
            headBuilder.Attributes["rowspan"] = rowSpan.ToString(CultureInfo.InvariantCulture);
        }
        if (startIndex == 0)
        {
            headBuilder.Attributes["data-edge-start"] = "";
        }
        if (endIndex == lastIndex)
        {
            headBuilder.Attributes["data-edge-end"] = "";
        }
    }

    private async Task<IHtmlContent> RenderBody(
        TagHelperContext context,
        TagHelperOutput output,
        DataGridContext gridContext,
        ColumnRenderPlan renderPlan,
        List<object?> items,
        UniqueIdDiscriminator idDiscriminator
    )
    {
        var bodyBuilder = new TagBuilder("tbody");
        bodyBuilder.Attributes.Add("data-slot", "table-body");
        bodyBuilder.Attributes.Add("class", "sa-table-body");

        var addRow = gridContext.AddRow is { } addRowDefinition
            ? RenderAddRow(gridContext, addRowDefinition.Content)
            : null;
        if (gridContext.AddRow is { Position: DataGridAddRowPosition.Top })
        {
            bodyBuilder.InnerHtml.AppendHtml(addRow!);
        }

        if (items.Count == 0 && NewItem is null)
        {
            var columnCount = GetColumnCount(gridContext);

            var emptyCellBuilder = new TagBuilder("td");
            emptyCellBuilder.Attributes.Add("data-slot", "table-cell");
            emptyCellBuilder.Attributes.Add("class", "sa-table-cell");
            emptyCellBuilder.Attributes.Add(
                "colspan",
                Math.Max(columnCount, 1).ToString(CultureInfo.InvariantCulture)
            );
            emptyCellBuilder.Attributes.Add("style", "height: 6rem; text-align: center");

            if (gridContext.EmptyContent is not null)
            {
                emptyCellBuilder.InnerHtml.AppendHtml(gridContext.EmptyContent);
            }
            else
            {
                emptyCellBuilder.InnerHtml.Append("No records found.");
            }

            // Marked, so the empty state can step aside for a row added in the page
            var emptyRowBuilder = new TagBuilder("tr");
            emptyRowBuilder.Attributes.Add("data-slot", "table-row");
            emptyRowBuilder.Attributes.Add("class", "sa-table-row");
            emptyRowBuilder.Attributes.Add("data-empty", "");
            emptyRowBuilder.InnerHtml.AppendHtml(emptyCellBuilder);

            bodyBuilder.InnerHtml.AppendHtml(emptyRowBuilder);
        }
        else
        {
            bodyBuilder.InnerHtml.AppendHtml(
                await RenderRows(context, output, gridContext, renderPlan, items, idDiscriminator)
            );
        }

        if (gridContext.AddRow is { Position: DataGridAddRowPosition.Bottom })
        {
            bodyBuilder.InnerHtml.AppendHtml(addRow!);
        }

        return bodyBuilder;
    }

    private static TagBuilder RenderAddRow(DataGridContext gridContext, string content)
    {
        var cellBuilder = new TagBuilder("td");
        cellBuilder.Attributes.Add("data-slot", "table-cell");
        cellBuilder.Attributes.Add("class", "sa-table-cell");
        cellBuilder.Attributes.Add(
            "colspan",
            Math.Max(GetColumnCount(gridContext), 1).ToString(CultureInfo.InvariantCulture)
        );
        cellBuilder.InnerHtml.AppendHtml(content);

        var rowBuilder = new TagBuilder("tr");
        rowBuilder.Attributes.Add("data-slot", "table-add-row");
        rowBuilder.Attributes.Add("class", "sa-table-row sa-table-add-row");
        rowBuilder.InnerHtml.AppendHtml(cellBuilder);

        return rowBuilder;
    }

    private async Task<IHtmlContent> RenderRows(
        TagHelperContext context,
        TagHelperOutput output,
        DataGridContext gridContext,
        ColumnRenderPlan renderPlan,
        List<object?> items,
        UniqueIdDiscriminator idDiscriminator
    )
    {
        // The details rows' ids start with the grid's id, or the id of its source tag
        var gridId =
            output.Attributes.TryGetAttribute("id", out var idAttribute)
            && idAttribute.Value?.ToString() is { Length: > 0 } id
                ? id
                : context.UniqueId;

        var editingKeys = (EditingKeys?.Cast<object?>() ?? [])
            .Select(key => Convert.ToString(key, CultureInfo.InvariantCulture))
            .OfType<string>()
            .ToHashSet();
        var rows = new List<(object? Item, string? Key, bool Editing)>();
        if (NewItem is not null)
        {
            rows.Add((NewItem, "new", true));
        }
        foreach (var item in items)
        {
            var key = KeyField is null ? null : DataGridFieldGetters.GetKey(item, KeyField);
            rows.Add((item, key, key is not null && editingKeys.Contains(key)));
        }

        var rowsBuilder = new HtmlContentBuilder();
        var canSkipRowPass =
            gridContext.RowDetail is null
            && NewItem is null
            && editingKeys.Count == 0
            && gridContext.Columns.All(column => column.CanRenderWithoutRowPass);

        // Preserve any outer value so nested grids restore correctly.
        var priorItem = ViewContext.ViewData[DataGridConsts.ItemKey];
        var templateInfo = ViewContext.ViewData.TemplateInfo;
        var priorPrefix = templateInfo.HtmlFieldPrefix;
        try
        {
            for (var i = 0; i < rows.Count; i++)
            {
                var (item, rowKey, editing) = rows[i];
                DataGridRowContext? currentRow = null;
                if (!canSkipRowPass)
                {
                    currentRow = new DataGridRowContext
                    {
                        Item = item,
                        RowIndex = i,
                        Editing = editing,
                        IsNew = NewItem is not null && i == 0,
                    };
                    gridContext.CurrentRow = currentRow;
                    ViewContext.ViewData[DataGridConsts.ItemKey] = item;
                    idDiscriminator.Value = rowKey is null ? $"r{i}" : ToIdPart(rowKey);

                    // An editing row's fields are named rows[key].Field, so several editing rows
                    // post apart.
                    templateInfo.HtmlFieldPrefix = editing
                        ? templateInfo.GetFullHtmlFieldName($"rows[{rowKey}]")
                        : priorPrefix;

                    // Row pass: re-execute the grid's child content; columns deposit their cells.
                    await output.GetChildContentAsync(useCachedResult: false);
                    templateInfo.HtmlFieldPrefix = priorPrefix;
                }

                var rowBuilder = new TagBuilder("tr");
                rowBuilder.Attributes.Add("data-slot", "table-row");
                rowBuilder.Attributes.Add("class", "sa-table-row");
                if (rowKey is not null)
                {
                    rowBuilder.Attributes.Add("data-key", rowKey);
                }
                if (editing)
                {
                    rowBuilder.Attributes.Add("data-editing", "");
                }

                // An editing row has no selection checkbox.
                if (gridContext.Selection is not null && editing)
                {
                    var emptySelectCell = BuildCell();
                    if (renderPlan.HasStartFrozen)
                    {
                        emptySelectCell.Attributes.Add("data-freeze", "start");
                    }
                    rowBuilder.InnerHtml.AppendHtml(emptySelectCell);
                }
                else if (gridContext.Selection is { } selection)
                {
                    var key = rowKey ?? "";

                    var selectCellBuilder = BuildCell();
                    if (renderPlan.HasStartFrozen)
                    {
                        selectCellBuilder.Attributes.Add("data-freeze", "start");
                    }
                    selectCellBuilder.InnerHtml.AppendHtml(
                        RenderCheckbox(
                            ariaLabel: $"Select row {key}",
                            rowSelect: true,
                            value: key,
                            name: selection.Name
                        )
                    );
                    rowBuilder.InnerHtml.AppendHtml(selectCellBuilder);
                }

                var rowDetail = gridContext.RowDetail;
                var expanded =
                    rowKey is not null && rowDetail?.ExpandedKeys.Contains(rowKey) == true;
                var detailRowId = rowKey is null ? null : $"{gridId}-detail-{ToIdPart(rowKey)}";
                if (rowDetail is { Toggle: DataGridRowDetailToggle.Start })
                {
                    var toggleCell = RenderToggleCell(
                        "td",
                        "table-cell",
                        "sa-table-cell",
                        all: false,
                        expanded,
                        detailRowId,
                        hidden: editing
                    );
                    if (renderPlan.HasStartFrozen)
                    {
                        toggleCell.Attributes.Add("data-freeze", "start");
                    }
                    rowBuilder.InnerHtml.AppendHtml(toggleCell);
                }

                for (var renderIndex = 0; renderIndex < renderPlan.ColumnOrder.Length; renderIndex++)
                {
                    var declaredIndex = renderPlan.ColumnOrder[renderIndex];
                    var column = gridContext.Columns[declaredIndex];
                    string? cellCssClass;
                    DataGridColumnAlign cellAlign;
                    string cellHtml;
                    if (canSkipRowPass)
                    {
                        cellCssClass = column.CssClass;
                        cellAlign = column.Align;
                        cellHtml = column.FormatPlainValue(column.GetValue(item));
                    }
                    else
                    {
                        var cell = currentRow!.Cells[declaredIndex];
                        cellCssClass = cell.CssClass;
                        cellAlign = cell.Align;
                        cellHtml = cell.Html;
                    }

                    var cellBuilder = BuildCell(cellCssClass);
                    if (cellAlign != DataGridColumnAlign.Start)
                    {
                        cellBuilder.Attributes.Add("data-align", cellAlign.GetDataAttributeText());
                    }
                    ApplyFreezeAttributes(cellBuilder, column.Freeze, renderIndex, renderPlan);
                    cellBuilder.InnerHtml.AppendHtml(cellHtml);
                    rowBuilder.InnerHtml.AppendHtml(cellBuilder);
                }

                if (rowDetail is { Toggle: DataGridRowDetailToggle.End })
                {
                    var toggleCell = RenderToggleCell(
                        "td",
                        "table-cell",
                        "sa-table-cell",
                        all: false,
                        expanded,
                        detailRowId,
                        hidden: editing
                    );
                    if (renderPlan.HasEndFrozen)
                    {
                        toggleCell.Attributes.Add("data-freeze", "end");
                    }
                    rowBuilder.InnerHtml.AppendHtml(toggleCell);
                }

                rowsBuilder.AppendHtml(rowBuilder);

                // An editing row has no details row: the page keeps the one it had.
                if (rowDetail is not null && !editing)
                {
                    var detailRowBuilder = new TagBuilder("tr");
                    foreach (
                        var (name, value) in TableRowDetailRendering.GetRowAttributes(expanded)
                    )
                    {
                        detailRowBuilder.Attributes.Add(name, value);
                    }
                    detailRowBuilder.Attributes.Add("class", "sa-table-row-detail");
                    if (detailRowId is not null)
                    {
                        detailRowBuilder.Attributes.Add("id", detailRowId);
                    }
                    detailRowBuilder.InnerHtml.AppendHtml(
                        TableRowDetailRendering.BuildCell(
                            new HtmlString(currentRow!.DetailHtml ?? ""),
                            GetColumnCount(gridContext)
                        )
                    );
                    rowsBuilder.AppendHtml(detailRowBuilder);
                }
            }
        }
        finally
        {
            if (!canSkipRowPass)
            {
                if (priorItem is null)
                {
                    ViewContext.ViewData.Remove(DataGridConsts.ItemKey);
                }
                else
                {
                    ViewContext.ViewData[DataGridConsts.ItemKey] = priorItem;
                }

                templateInfo.HtmlFieldPrefix = priorPrefix;
                gridContext.CurrentRow = null;
                idDiscriminator.Value = null;
            }
        }

        return rowsBuilder;
    }

    private static TagBuilder BuildCell(string? cssClass = null)
    {
        var cellBuilder = new TagBuilder("td");
        cellBuilder.Attributes.Add("data-slot", "table-cell");
        cellBuilder.Attributes.Add("class", JoinCssClasses("sa-table-cell", cssClass));
        return cellBuilder;
    }

    private static ColumnRenderPlan ComputeRenderPlan(DataGridContext gridContext)
    {
        var count = gridContext.Columns.Count;
        var startIndices = new List<int>();
        var normalIndices = new List<int>();
        var endIndices = new List<int>();

        for (var i = 0; i < count; i++)
        {
            switch (gridContext.Columns[i].Freeze)
            {
                case DataGridColumnFreeze.Start:
                    startIndices.Add(i);
                    break;
                case DataGridColumnFreeze.End:
                    endIndices.Add(i);
                    break;
                default:
                    normalIndices.Add(i);
                    break;
            }
        }

        var order = new int[count];
        var cursor = 0;
        foreach (var index in startIndices)
        {
            order[cursor++] = index;
        }
        foreach (var index in normalIndices)
        {
            order[cursor++] = index;
        }
        foreach (var index in endIndices)
        {
            order[cursor++] = index;
        }

        var lastStartRenderIndex = startIndices.Count > 0 ? startIndices.Count - 1 : -1;
        var firstEndRenderIndex = endIndices.Count > 0 ? startIndices.Count + normalIndices.Count : -1;

        return new ColumnRenderPlan(order, lastStartRenderIndex, firstEndRenderIndex);
    }

    private static void ApplyFreezeAttributes(
        TagBuilder builder,
        DataGridColumnFreeze freeze,
        int renderIndex,
        ColumnRenderPlan renderPlan
    )
    {
        if (freeze == DataGridColumnFreeze.None)
        {
            return;
        }

        builder.Attributes.Add("data-freeze", freeze.GetDataAttributeText());
        if (renderIndex == renderPlan.LastStartRenderIndex)
        {
            builder.Attributes.Add("data-freeze-edge", "start");
        }
        else if (renderIndex == renderPlan.FirstEndRenderIndex)
        {
            builder.Attributes.Add("data-freeze-edge", "end");
        }
    }

    private readonly record struct ColumnRenderPlan(
        int[] ColumnOrder,
        int LastStartRenderIndex,
        int FirstEndRenderIndex
    )
    {
        public bool HasStartFrozen => LastStartRenderIndex >= 0;

        public bool HasEndFrozen => FirstEndRenderIndex >= 0;

        public bool HasAnyFrozen => HasStartFrozen || HasEndFrozen;
    }

    private static int GetColumnCount(DataGridContext gridContext) =>
        gridContext.Columns.Count
        + (gridContext.Selection is null ? 0 : 1)
        + (gridContext.RowDetail is { Toggle: not DataGridRowDetailToggle.None } ? 1 : 0);

    // An id may not contain whitespace
    private static string ToIdPart(string key) =>
        string.Concat(key.Select(c => char.IsWhiteSpace(c) ? '_' : c));

    private TagBuilder RenderToggleCell(
        string tagName,
        string slot,
        string cssClass,
        bool all,
        bool expanded = false,
        string? controls = null,
        bool hidden = false
    )
    {
        var toggleBuilder = new TagBuilder("button");
        toggleBuilder.Attributes.Add("type", "button");
        toggleBuilder.Attributes.Add(
            "aria-label",
            all ? "Toggle all row details" : "Toggle row details"
        );
        toggleBuilder.Attributes.Add("aria-expanded", expanded ? "true" : "false");
        toggleBuilder.Attributes.Add("data-slot", "table-row-detail-toggle");
        if (all)
        {
            toggleBuilder.Attributes.Add("data-all", "true");
        }
        toggleBuilder.Attributes.Add(
            "class",
            JoinCssClasses(
                ButtonRenderingHelper.GetCssClasses(ButtonVariant.Ghost, ButtonSize.IconSmall),
                "sa-table-row-detail-toggle"
            )
        );
        if (controls is not null)
        {
            toggleBuilder.Attributes.Add("aria-controls", controls);
        }

        // An editing row keeps its toggle, hidden: the details indent is measured from the
        // toggle's column.
        if (hidden)
        {
            toggleBuilder.Attributes.Add("hidden", "hidden");
        }
        toggleBuilder.InnerHtml.AppendHtml(
            _iconOptions.RenderIcon(SemanticIconRole.RowDetailIndicator)
        );

        var cellBuilder = new TagBuilder(tagName);
        cellBuilder.Attributes.Add("data-slot", slot);
        cellBuilder.Attributes.Add("class", cssClass);
        cellBuilder.Attributes.Add("style", "width: 1px");
        cellBuilder.InnerHtml.AppendHtml(toggleBuilder);
        return cellBuilder;
    }

    private TagBuilder RenderCheckbox(
        string ariaLabel,
        bool rowSelect,
        string? value,
        string? name
    )
    {
        var inputBuilder = new TagBuilder("input") { TagRenderMode = TagRenderMode.StartTag };
        inputBuilder.Attributes.Add("type", "checkbox");
        if (rowSelect)
        {
            inputBuilder.Attributes.Add("data-row-select", "");
        }
        if (value is not null)
        {
            inputBuilder.Attributes.Add("value", value);
        }
        inputBuilder.Attributes.Add("aria-label", ariaLabel);
        if (name is not null)
        {
            inputBuilder.Attributes.Add("name", name);
        }
        inputBuilder.Attributes.Add("data-slot", "input");
        inputBuilder.Attributes.Add("class", "sa-checkbox");

        var indicatorBuilder = new TagBuilder("span");
        indicatorBuilder.Attributes.Add("class", "sa-checkbox-indicator");
        indicatorBuilder.InnerHtml.AppendHtml(
            _iconOptions.RenderIcon(
                SemanticIconRole.CheckboxSelected,
                ("class", "sa-checkbox-indicator-icon")
            )
        );

        var wrapperBuilder = new TagBuilder("span");
        wrapperBuilder.Attributes.Add("class", "sa-input-control-wrapper");
        wrapperBuilder.InnerHtml.AppendHtml(inputBuilder);
        wrapperBuilder.InnerHtml.AppendHtml(indicatorBuilder);
        return wrapperBuilder;
    }
}
