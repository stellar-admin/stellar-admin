using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a searchable menu of commands or options that the keyboard navigates from one
///     search input.
/// </summary>
[HtmlTargetElement("sa-command")]
public sealed class CommandTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets a value that indicates whether an item is highlighted before the user
    ///     moves the highlight.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the first item is highlighted, and the best match as the
    ///     user types, so Enter runs it; otherwise, <see langword="false" />. The default is
    ///     <see langword="true" />.
    /// </value>
    [HtmlAttributeName("auto-highlight")]
    public bool? AutoHighlight { get; set; }

    /// <summary>
    ///     Gets or sets the pages that are open when the command loads.
    /// </summary>
    /// <value>
    ///     A comma-separated list of <c>&lt;sa-command-page&gt;</c> values, from the first page
    ///     opened to the current one. The default is the first page.
    /// </value>
    [HtmlAttributeName("default-pages")]
    public string? DefaultPages { get; set; }

    /// <summary>
    ///     Gets or sets the search text when the command loads.
    /// </summary>
    [HtmlAttributeName("default-query")]
    public string? DefaultQuery { get; set; }

    /// <summary>
    ///     Gets or sets the <c>value</c> of the item that is highlighted when the command loads.
    /// </summary>
    /// <value>
    ///     The default is the first item.
    /// </value>
    [HtmlAttributeName("default-value")]
    public string? DefaultValue { get; set; }

    /// <summary>
    ///     Gets or sets how the items are filtered as the user types.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies how the items are filtered. The default is
    ///     <see cref="CommandFilter.Fuzzy" />.
    /// </value>
    /// <remarks>
    ///     Use <see cref="CommandFilter.None" /> when the application supplies the matching items
    ///     itself.
    /// </remarks>
    [HtmlAttributeName("filter")]
    public CommandFilter? Filter { get; set; }

    /// <summary>
    ///     Gets or sets the visually hidden label of the search input.
    /// </summary>
    [HtmlAttributeName("label")]
    public string? Label { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether keyboard navigation wraps around the list.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if moving past the last item goes to the first, and back;
    ///     otherwise, <see langword="false" />. The default is <see langword="true" />.
    /// </value>
    [HtmlAttributeName("loop")]
    public bool? Loop { get; set; }

    /// <summary>
    ///     Gets or sets what screen readers hear once a command's action has been running for a
    ///     second.
    /// </summary>
    /// <value>
    ///     The announcement, in the page's language. An empty string announces nothing.
    /// </value>
    [HtmlAttributeName("pending-announcement")]
    public string? PendingAnnouncement { get; set; }

    /// <summary>
    ///     Gets or sets the context of the executing view.
    /// </summary>
    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext? ViewContext { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var effectiveFilter = Filter ?? CommandFilter.Fuzzy;
        var commandId =
            output.Attributes["id"]?.Value?.ToString() ?? $"sa-command-{GetUniqueId(context)}";
        var labelId = string.IsNullOrEmpty(Label) ? null : $"{commandId}-label";

        SetContext(
            context,
            new CommandContext
            {
                InputId = $"{commandId}-input",
                LabelId = labelId,
                ListId = $"{commandId}-list",
            }
        );

        output.TagName = "ui-command";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("id", commandId);
        if (effectiveFilter != CommandFilter.Fuzzy)
        {
            output.Attributes.SetAttribute("filter", effectiveFilter.GetDataAttributeText());
        }

        if (AutoHighlight == false)
        {
            output.Attributes.SetAttribute("auto-highlight", "false");
        }

        if (!string.IsNullOrEmpty(DefaultPages))
        {
            output.Attributes.SetAttribute("default-pages", DefaultPages);
        }

        if (!string.IsNullOrEmpty(DefaultQuery))
        {
            output.Attributes.SetAttribute("default-query", DefaultQuery);
        }

        if (!string.IsNullOrEmpty(DefaultValue))
        {
            output.Attributes.SetAttribute("default-value", DefaultValue);
        }

        if (PendingAnnouncement is not null)
        {
            output.Attributes.SetAttribute("pending-announcement", PendingAnnouncement);
        }

        if (Loop == false)
        {
            output.Attributes.SetAttribute("loop", "false");
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-command", output.GetUserSuppliedClass())
        );

        if (labelId is not null)
        {
            var label = new TagBuilder("label");
            label.Attributes["id"] = labelId;
            label.Attributes["class"] = "sr-only";
            label.InnerHtml.Append(Label!);
            output.PreContent.AppendHtml(label);
        }

        ModuleScript.AppendOnce(output, ViewContext, "command.js");

        return Task.CompletedTask;
    }
}
