using System.Globalization;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

internal sealed class RepeaterRenderer(
    IconOptions icons,
    ICompositeViewEngine viewEngine,
    ViewContext viewContext,
    string? addText,
    string? itemLabel
)
{
    private IHtmlContent RenderActionButton(
        string wrapperTag,
        string slot,
        SemanticIconRole iconRole,
        string label,
        bool disabled
    )
    {
        var button = new TagBuilder("button");
        button.Attributes["type"] = "button";
        button.Attributes["class"] = "sa-repeater-action";
        button.Attributes["data-slot"] = slot;
        button.Attributes["aria-label"] = label;
        if (disabled)
        {
            button.Attributes["disabled"] = "disabled";
        }

        button.InnerHtml.AppendHtml(icons.RenderIcon(iconRole, ("aria-hidden", "true")));

        var wrapper = new TagBuilder(wrapperTag);
        wrapper.InnerHtml.AppendHtml(button);
        return wrapper;
    }

    internal IHtmlContent RenderAddControl(
        RepeaterLayout layout,
        int count,
        int? maxItems,
        bool full,
        bool disabled,
        Dictionary<string, string> texts
    )
    {
        var button = new TagBuilder("button");
        button.Attributes["type"] = "button";
        button.Attributes["data-slot"] = "repeater-add";
        button.Attributes["class"] =
            layout == RepeaterLayout.Cards
                ? "sa-button sa-button-outline sa-button-sm"
                : "sa-repeater-footer-add";

        if (full)
        {
            button.Attributes["disabled"] = "disabled";
            if (texts.TryGetValue("full", out var fullTitle))
            {
                button.Attributes["title"] = fullTitle;
            }
        }
        else if (disabled)
        {
            button.Attributes["disabled"] = "disabled";
        }

        button.InnerHtml.AppendHtml(
            icons.RenderIcon(SemanticIconRole.CollectionEditorAdd, ("aria-hidden", "true"))
        );

        var label = new TagBuilder("span");
        label.InnerHtml.Append(addText ?? "Add item");
        button.InnerHtml.AppendHtml(label);

        TagBuilder? countElement = null;
        if (maxItems != null && texts.TryGetValue("count", out var countTemplate))
        {
            countElement = new TagBuilder("ui-sa-repeater-count");
            countElement.Attributes["class"] = "sa-repeater-count";
            countElement.Attributes["data-slot"] = "repeater-count";
            if (count == 0)
            {
                countElement.Attributes["hidden"] = "hidden";
            }

            countElement.InnerHtml.Append(
                countTemplate.Replace(
                    "{count}",
                    RepeaterTagHelper.Number(count),
                    StringComparison.Ordinal
                )
            );
        }

        if (layout == RepeaterLayout.Cards)
        {
            var wrapper = new TagBuilder("ui-sa-repeater-add");
            wrapper.InnerHtml.AppendHtml(button);

            var footer = new TagBuilder("div");
            footer.Attributes["class"] = "sa-repeater-card-footer";
            footer.InnerHtml.AppendHtml(wrapper);
            if (countElement != null)
            {
                footer.InnerHtml.AppendHtml(countElement);
            }

            return footer;
        }

        if (countElement != null)
        {
            button.InnerHtml.AppendHtml(countElement);
        }

        var addWrapper = new TagBuilder("ui-sa-repeater-add");
        addWrapper.InnerHtml.AppendHtml(button);
        return addWrapper;
    }

    internal async Task<IHtmlContent> RenderCardItemAsync(
        TagHelperOutput output,
        IView? partialView,
        UniqueIdDiscriminator idDiscriminator,
        string name,
        string sanitizedPrefix,
        object item,
        int? index,
        bool numbered,
        bool sortable,
        bool duplicatable,
        bool disabled,
        bool readOnly,
        bool full,
        bool atMin,
        Dictionary<string, string> texts
    )
    {
        var token = index is { } i ? RepeaterTagHelper.Number(i) : "__index__";
        var displayNumber = index is { } n ? n + 1 : 1;
        var rowPrefix = $"{name}[{token}]";

        viewContext.ViewData[RepeaterConsts.ItemKey] = item;
        viewContext.ViewData.TemplateInfo.HtmlFieldPrefix = rowPrefix;
        idDiscriminator.Value = $"{sanitizedPrefix}_{token}_";

        IHtmlContent bodyContent;
        if (partialView != null)
        {
            bodyContent = await RenderPartialAsync(partialView, item, rowPrefix);
        }
        else
        {
            bodyContent = await output.GetChildContentAsync(useCachedResult: false);
        }

        var itemEl = new TagBuilder("ui-sa-repeater-item");
        itemEl.Attributes["class"] = "sa-repeater-item";
        itemEl.Attributes["role"] = "listitem";
        itemEl.Attributes["data-slot"] = "repeater-item";

        var showHeader = sortable || numbered || !string.IsNullOrWhiteSpace(itemLabel) || !readOnly;
        if (showHeader)
        {
            var header = new TagBuilder("div");
            header.Attributes["class"] = "sa-repeater-item-header";

            if (sortable)
            {
                header.InnerHtml.AppendHtml(
                    RenderHandle(
                        RepeaterTagHelper.Format(texts["move"], displayNumber),
                        disabled,
                        numberText: null
                    )
                );
            }

            var title = new TagBuilder("span");
            title.Attributes["class"] = "sa-repeater-item-title";
            if (!string.IsNullOrWhiteSpace(itemLabel))
            {
                var labelSpan = new TagBuilder("span");
                labelSpan.Attributes["class"] = "sa-repeater-item-label";
                labelSpan.InnerHtml.Append(itemLabel);
                title.InnerHtml.AppendHtml(labelSpan);
            }

            if (numbered)
            {
                var numberSpan = new TagBuilder("span");
                numberSpan.Attributes["class"] = "sa-repeater-number";
                numberSpan.InnerHtml.Append(RepeaterTagHelper.Number(displayNumber));
                title.InnerHtml.AppendHtml(numberSpan);
            }

            header.InnerHtml.AppendHtml(title);

            if (!readOnly)
            {
                var actions = new TagBuilder("div");
                actions.Attributes["class"] = "sa-repeater-item-actions";
                if (duplicatable)
                {
                    actions.InnerHtml.AppendHtml(
                        RenderActionButton(
                            "ui-sa-repeater-duplicate",
                            "repeater-duplicate",
                            SemanticIconRole.CollectionEditorDuplicate,
                            RepeaterTagHelper.Format(texts["duplicate"], displayNumber),
                            disabled || full
                        )
                    );
                }

                actions.InnerHtml.AppendHtml(
                    RenderActionButton(
                        "ui-sa-repeater-remove",
                        "repeater-remove",
                        SemanticIconRole.CollectionEditorRemove,
                        RepeaterTagHelper.Format(texts["remove"], displayNumber),
                        disabled || atMin
                    )
                );

                header.InnerHtml.AppendHtml(actions);
            }

            itemEl.InnerHtml.AppendHtml(header);
        }

        var body = new TagBuilder("div");
        body.Attributes["class"] = "sa-repeater-item-body";
        body.InnerHtml.AppendHtml(bodyContent);
        itemEl.InnerHtml.AppendHtml(body);

        return itemEl;
    }

    private IHtmlContent RenderHandle(string label, bool disabled, string? numberText)
    {
        var button = new TagBuilder("button");
        button.Attributes["type"] = "button";
        button.Attributes["class"] = "sa-repeater-handle";
        button.Attributes["data-slot"] = "repeater-handle";
        button.Attributes["aria-label"] = label;
        if (disabled)
        {
            button.Attributes["disabled"] = "disabled";
        }

        if (numberText != null)
        {
            var numberSpan = new TagBuilder("span");
            numberSpan.Attributes["class"] = "sa-repeater-number";
            numberSpan.Attributes["aria-hidden"] = "true";
            numberSpan.InnerHtml.Append(numberText);
            button.InnerHtml.AppendHtml(numberSpan);
        }

        button.InnerHtml.AppendHtml(
            icons.RenderIcon(SemanticIconRole.CollectionEditorHandle, ("aria-hidden", "true"))
        );

        var wrapper = new TagBuilder("ui-sa-repeater-handle");
        wrapper.InnerHtml.AppendHtml(button);
        return wrapper;
    }

    private async Task<IHtmlContent> RenderPartialAsync(
        IView partialView,
        object item,
        string rowPrefix
    )
    {
        var viewData = new ViewDataDictionary<object?>(viewContext.ViewData, item) { Model = item };
        viewData.TemplateInfo.HtmlFieldPrefix = rowPrefix;

        using var writer = new StringWriter();
        await partialView.RenderAsync(new ViewContext(viewContext, partialView, viewData, writer));
        return new HtmlString(writer.ToString());
    }

    internal static IHtmlContent RenderTableHead(
        List<RepeaterColumnDefinition> columns,
        bool numbered,
        bool sortable,
        bool readOnly
    )
    {
        var thead = new TagBuilder("thead");
        thead.Attributes["class"] = "sa-repeater-table-head";
        var tr = new TagBuilder("tr");

        if (numbered || sortable)
        {
            var gutterTh = new TagBuilder("th");
            gutterTh.Attributes["class"] = "sa-repeater-col-gutter";
            gutterTh.Attributes["scope"] = "col";
            if (numbered)
            {
                gutterTh.InnerHtml.Append("#");
            }

            tr.InnerHtml.AppendHtml(gutterTh);
        }

        foreach (var column in columns)
        {
            var th = new TagBuilder("th");
            th.Attributes["scope"] = "col";
            if (!string.IsNullOrWhiteSpace(column.CssClass))
            {
                th.Attributes["class"] = column.CssClass;
            }

            if (column.Align == RepeaterColumnAlign.End)
            {
                th.Attributes["data-align"] = "end";
            }

            if (!string.IsNullOrWhiteSpace(column.Title))
            {
                th.InnerHtml.Append(column.Title);
            }

            tr.InnerHtml.AppendHtml(th);
        }

        if (!readOnly)
        {
            var actionsTh = new TagBuilder("th");
            actionsTh.Attributes["class"] = "sa-repeater-col-actions";
            actionsTh.Attributes["scope"] = "col";
            tr.InnerHtml.AppendHtml(actionsTh);
        }

        thead.InnerHtml.AppendHtml(tr);
        return thead;
    }

    internal async Task<IHtmlContent> RenderTableRowAsync(
        TagHelperOutput output,
        RepeaterContext repeaterContext,
        UniqueIdDiscriminator idDiscriminator,
        string name,
        string sanitizedPrefix,
        object item,
        int? index,
        bool numbered,
        bool sortable,
        bool duplicatable,
        bool disabled,
        bool readOnly,
        bool full,
        bool atMin,
        Dictionary<string, string> texts
    )
    {
        var token = index is { } i ? RepeaterTagHelper.Number(i) : "__index__";
        var displayNumber = index is { } n ? n + 1 : 1;

        repeaterContext.CurrentRowCells.Clear();
        viewContext.ViewData[RepeaterConsts.ItemKey] = item;
        viewContext.ViewData.TemplateInfo.HtmlFieldPrefix = $"{name}[{token}]";
        idDiscriminator.Value = $"{sanitizedPrefix}_{token}_";

        await output.GetChildContentAsync(useCachedResult: false);

        var tr = new TagBuilder("tr");
        tr.Attributes["class"] = "sa-repeater-item sa-repeater-table-row";
        tr.Attributes["data-slot"] = "repeater-item";

        if (numbered || sortable)
        {
            var gutterTd = new TagBuilder("td");
            gutterTd.Attributes["class"] = "sa-repeater-cell-gutter";
            var inner = new TagBuilder("div");
            inner.Attributes["class"] = "sa-repeater-gutter-inner";

            if (sortable)
            {
                inner.InnerHtml.AppendHtml(
                    RenderHandle(
                        RepeaterTagHelper.Format(texts["move"], displayNumber),
                        disabled,
                        numbered ? RepeaterTagHelper.Number(displayNumber) : null
                    )
                );
            }
            else if (numbered)
            {
                var numberSpan = new TagBuilder("span");
                numberSpan.Attributes["class"] = "sa-repeater-number";
                numberSpan.InnerHtml.Append(RepeaterTagHelper.Number(displayNumber));
                inner.InnerHtml.AppendHtml(numberSpan);
            }

            gutterTd.InnerHtml.AppendHtml(inner);
            tr.InnerHtml.AppendHtml(gutterTd);
        }

        foreach (var (column, cellContent) in repeaterContext.CurrentRowCells)
        {
            var td = new TagBuilder("td");
            td.Attributes["class"] = StellarAdminTagHelperBase.JoinCssClasses(
                "sa-repeater-cell",
                column.CssClass
            );
            if (column.Align == RepeaterColumnAlign.End)
            {
                td.Attributes["data-align"] = "end";
            }

            td.InnerHtml.AppendHtml(cellContent);
            tr.InnerHtml.AppendHtml(td);
        }

        if (!readOnly)
        {
            var actionsTd = new TagBuilder("td");
            actionsTd.Attributes["class"] = "sa-repeater-cell-actions";
            var actionsInner = new TagBuilder("div");
            actionsInner.Attributes["class"] = "sa-repeater-actions-inner";

            if (duplicatable)
            {
                actionsInner.InnerHtml.AppendHtml(
                    RenderActionButton(
                        "ui-sa-repeater-duplicate",
                        "repeater-duplicate",
                        SemanticIconRole.CollectionEditorDuplicate,
                        RepeaterTagHelper.Format(texts["duplicate"], displayNumber),
                        disabled || full
                    )
                );
            }

            actionsInner.InnerHtml.AppendHtml(
                RenderActionButton(
                    "ui-sa-repeater-remove",
                    "repeater-remove",
                    SemanticIconRole.CollectionEditorRemove,
                    RepeaterTagHelper.Format(texts["remove"], displayNumber),
                    disabled || atMin
                )
            );

            actionsTd.InnerHtml.AppendHtml(actionsInner);
            tr.InnerHtml.AppendHtml(actionsTd);
        }

        return tr;
    }

    internal IView ResolveView(string viewName)
    {
        var getViewResult = viewEngine.GetView(
            viewContext.ExecutingFilePath,
            viewName,
            isMainPage: false
        );
        var result = getViewResult.Success
            ? getViewResult
            : viewEngine.FindView(viewContext, viewName, isMainPage: false);
        if (!result.Success)
        {
            var searchedLocations = getViewResult
                .SearchedLocations.Concat(result.SearchedLocations)
                .Distinct();
            throw new InvalidOperationException(
                $"The partial view '{viewName}' was not found. The following locations were "
                    + $"searched: {string.Join(", ", searchedLocations)}."
            );
        }

        return result.View;
    }
}
