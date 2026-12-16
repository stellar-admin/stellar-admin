using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a field-by-field comparison of a record change, supporting split, unified, and
///     inline layouts as well as single-column create and delete views.
/// </summary>
[HtmlTargetElement("sa-diff")]
public sealed class DiffTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets the column heading for the after values in split view.
    /// </summary>
    /// <value>The heading text. The default is <c>"After"</c>.</value>
    [HtmlAttributeName("after-label")]
    public string? AfterLabel { get; set; }

    /// <summary>
    ///     Gets or sets the column heading for the before values in split view.
    /// </summary>
    /// <value>The heading text. The default is <c>"Before"</c>.</value>
    [HtmlAttributeName("before-label")]
    public string? BeforeLabel { get; set; }

    /// <summary>
    ///     Gets or sets the column heading for the field names in split view.
    /// </summary>
    /// <value>The heading text. The default is <c>"Field"</c>.</value>
    [HtmlAttributeName("field-label")]
    public string? FieldLabel { get; set; }

    /// <summary>
    ///     Gets or sets the kind of record change displayed by this diff.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the operation. The default is
    ///     <see cref="DiffOperation.Update" />.
    /// </value>
    [HtmlAttributeName("operation")]
    public DiffOperation? Operation { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the header toolbar is rendered.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to show the summary and view controls; otherwise,
    ///     <see langword="false" />. The default is <see langword="true" />.
    /// </value>
    [HtmlAttributeName("show-toolbar")]
    public bool? ShowToolbar { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether unchanged fields are shown initially.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to show unchanged fields on initial render; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("show-unchanged")]
    public bool? ShowUnchanged { get; set; }

    /// <summary>
    ///     Gets or sets a custom summary label shown in the toolbar instead of automatic change counts.
    /// </summary>
    [HtmlAttributeName("summary")]
    public string? Summary { get; set; }

    /// <summary>
    ///     Gets or sets the initial layout used to display before and after values.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the layout. The default is
    ///     <see cref="DiffView.Split" />.
    /// </value>
    [HtmlAttributeName("view")]
    public DiffView? View { get; set; }

    /// <summary>
    ///     Gets or sets the current view context.
    /// </summary>
    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext? ViewContext { get; set; }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var effectiveOperation = Operation ?? DiffOperation.Update;
        var effectiveView = View ?? DiffView.Split;
        var effectiveShowUnchanged = ShowUnchanged ?? false;
        var effectiveShowToolbar = ShowToolbar ?? true;

        var diffContext = new DiffContext(effectiveOperation);
        SetContext(context, diffContext);

        var childContent = await output.GetChildContentAsync();

        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "diff");
        output.Attributes.SetAttribute("data-operation", effectiveOperation.GetDataAttributeText());
        output.Attributes.SetAttribute("data-view", effectiveView.GetDataAttributeText());
        output.Attributes.SetAttribute(
            "data-show-unchanged",
            effectiveShowUnchanged ? "true" : "false"
        );
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-diff", output.GetUserSuppliedClass())
        );

        var content = new HtmlContentBuilder();

        var hasInteractiveControls =
            effectiveShowToolbar
            && (effectiveOperation == DiffOperation.Update || diffContext.UnchangedCount > 0);

        if (effectiveShowToolbar)
        {
            content.AppendHtml(
                BuildHeader(
                    diffContext,
                    effectiveOperation,
                    effectiveView,
                    effectiveShowUnchanged
                )
            );
        }

        if (effectiveOperation == DiffOperation.Update)
        {
            content.AppendHtml(BuildColumnHead());
        }

        var body = new TagBuilder("div");
        body.AddCssClass("sa-diff-body");
        body.Attributes["data-slot"] = "diff-body";
        body.InnerHtml.AppendHtml(childContent);
        content.AppendHtml(body);

        output.Content.SetHtmlContent(content);

        if (hasInteractiveControls)
        {
            ModuleScript.AppendOnce(output, ViewContext, "diff.js");
        }
    }

    private TagBuilder BuildHeader(
        DiffContext diffContext,
        DiffOperation operation,
        DiffView view,
        bool showUnchanged
    )
    {
        var header = new TagBuilder("div");
        header.AddCssClass("sa-diff-header");
        header.Attributes["data-slot"] = "diff-header";

        var summary = new TagBuilder("div");
        summary.AddCssClass("sa-diff-summary");
        summary.Attributes["data-slot"] = "diff-summary";

        if (!string.IsNullOrWhiteSpace(Summary))
        {
            var statChange = operation switch
            {
                DiffOperation.Create => DiffChange.Added,
                DiffOperation.Delete => DiffChange.Removed,
                _ => (DiffChange?)null,
            };
            summary.InnerHtml.AppendHtml(BuildStat(Summary, statChange));
        }
        else
        {
            AppendAutoSummary(summary, diffContext, operation);
        }

        header.InnerHtml.AppendHtml(summary);

        var hasToggle = diffContext.UnchangedCount > 0;
        var hasSwitcher = operation == DiffOperation.Update;

        if (hasToggle || hasSwitcher)
        {
            var controls = new TagBuilder("div");
            controls.AddCssClass("sa-diff-controls");
            controls.Attributes["data-slot"] = "diff-controls";

            if (hasToggle)
            {
                controls.InnerHtml.AppendHtml(
                    BuildUnchangedToggle(diffContext.UnchangedCount, showUnchanged)
                );
            }

            if (hasSwitcher)
            {
                controls.InnerHtml.AppendHtml(BuildViewSwitcher(view));
            }

            header.InnerHtml.AppendHtml(controls);
        }

        return header;
    }

    private static void AppendAutoSummary(
        TagBuilder summary,
        DiffContext diffContext,
        DiffOperation operation
    )
    {
        if (operation == DiffOperation.Create)
        {
            var count = diffContext.TotalCount;
            summary.InnerHtml.AppendHtml(
                BuildStat(
                    count == 1 ? "1 field added" : $"{count} fields added",
                    DiffChange.Added
                )
            );
            return;
        }

        if (operation == DiffOperation.Delete)
        {
            var count = diffContext.TotalCount;
            summary.InnerHtml.AppendHtml(
                BuildStat(
                    count == 1 ? "1 field removed" : $"{count} fields removed",
                    DiffChange.Removed
                )
            );
            return;
        }

        var any = false;
        if (diffContext.ModifiedCount > 0)
        {
            summary.InnerHtml.AppendHtml(
                BuildStat($"{diffContext.ModifiedCount} modified", DiffChange.Modified)
            );
            any = true;
        }

        if (diffContext.AddedCount > 0)
        {
            summary.InnerHtml.AppendHtml(
                BuildStat($"{diffContext.AddedCount} added", DiffChange.Added)
            );
            any = true;
        }

        if (diffContext.RemovedCount > 0)
        {
            summary.InnerHtml.AppendHtml(
                BuildStat($"{diffContext.RemovedCount} removed", DiffChange.Removed)
            );
            any = true;
        }

        if (!any)
        {
            summary.InnerHtml.AppendHtml(BuildStat("No changes", null));
        }
    }

    private static TagBuilder BuildStat(string text, DiffChange? change)
    {
        var stat = new TagBuilder("span");
        stat.AddCssClass("sa-diff-stat");
        stat.Attributes["data-slot"] = "diff-stat";

        if (change is { } c)
        {
            stat.Attributes["data-change"] = c.GetDataAttributeText();
        }

        var dot = new TagBuilder("span");
        dot.AddCssClass("sa-diff-stat-dot");
        dot.Attributes["aria-hidden"] = "true";
        stat.InnerHtml.AppendHtml(dot);
        stat.InnerHtml.Append(text);

        return stat;
    }

    private static TagBuilder BuildUnchangedToggle(int unchangedCount, bool isChecked)
    {
        var label = new TagBuilder("label");
        label.AddCssClass("sa-diff-toggle");
        label.Attributes["data-slot"] = "diff-toggle";

        var checkbox = new TagBuilder("input") { TagRenderMode = TagRenderMode.SelfClosing };
        checkbox.Attributes["type"] = "checkbox";
        checkbox.Attributes["data-slot"] = "diff-unchanged-toggle";
        if (isChecked)
        {
            checkbox.Attributes["checked"] = "checked";
        }

        label.InnerHtml.AppendHtml(checkbox);
        label.InnerHtml.Append($"Show unchanged ({unchangedCount})");

        return label;
    }

    private static TagBuilder BuildViewSwitcher(DiffView activeView)
    {
        var switcher = new TagBuilder("div");
        switcher.AddCssClass("sa-diff-switcher");
        switcher.Attributes["data-slot"] = "diff-switcher";
        switcher.Attributes["role"] = "group";
        switcher.Attributes["aria-label"] = "Diff view";

        switcher.InnerHtml.AppendHtml(BuildViewButton(DiffView.Split, "Split", activeView));
        switcher.InnerHtml.AppendHtml(BuildViewButton(DiffView.Unified, "Unified", activeView));
        switcher.InnerHtml.AppendHtml(BuildViewButton(DiffView.Inline, "Inline", activeView));

        return switcher;
    }

    private static TagBuilder BuildViewButton(DiffView view, string label, DiffView activeView)
    {
        var button = new TagBuilder("button");
        button.AddCssClass("sa-diff-switcher-btn");
        button.Attributes["type"] = "button";
        button.Attributes["data-slot"] = "diff-view-btn";
        button.Attributes["data-diff-view"] = view.GetDataAttributeText();
        button.Attributes["aria-pressed"] = view == activeView ? "true" : "false";
        button.InnerHtml.Append(label);

        return button;
    }

    private TagBuilder BuildColumnHead()
    {
        var head = new TagBuilder("div");
        head.AddCssClass("sa-diff-col-head");
        head.Attributes["data-slot"] = "diff-col-head";
        head.Attributes["aria-hidden"] = "true";

        head.InnerHtml.AppendHtml(BuildColumnCell(FieldLabel ?? "Field"));
        head.InnerHtml.AppendHtml(BuildColumnCell(BeforeLabel ?? "Before"));
        head.InnerHtml.AppendHtml(BuildColumnCell(AfterLabel ?? "After"));

        return head;
    }

    private static TagBuilder BuildColumnCell(string text)
    {
        var cell = new TagBuilder("div");
        cell.InnerHtml.Append(text);
        return cell;
    }
}
