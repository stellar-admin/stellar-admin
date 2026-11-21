using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a tab that shows its panel when selected.
/// </summary>
/// <remarks>
///     Place the tab in the <c>&lt;sa-tab-list&gt;</c> of a <c>&lt;sa-tabs&gt;</c>.
/// </remarks>
[HtmlTargetElement("sa-tab")]
public sealed class TabTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets the <c>id</c> of the <c>&lt;sa-tab-panel&gt;</c> that the tab shows.
    /// </summary>
    /// <remarks>
    ///     Required.
    /// </remarks>
    [HtmlAttributeName("for")]
    public string? For { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the tab is disabled.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the tab is disabled and can't be selected; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("disabled")]
    public bool? Disabled { get; set; }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">
    ///     The tab isn't inside a <c>&lt;sa-tabs&gt;</c>, or <see cref="For" /> isn't set.
    /// </exception>
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var tabs =
            GetContext<TabsContext>(context)
            ?? throw new InvalidOperationException("<sa-tab> must be inside <sa-tabs>.");
        if (string.IsNullOrWhiteSpace(For))
        {
            throw new InvalidOperationException(
                "<sa-tab> needs a for attribute naming the id of its <sa-tab-panel>."
            );
        }

        var tabId = output.Attributes["id"]?.Value?.ToString() is { Length: > 0 } id
            ? id
            : $"{For}-tab";
        tabs.SelectedPanelId ??= For;
        var isSelected = tabs.SelectedPanelId == For;

        output.TagName = "button";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("type", "button");
        output.Attributes.SetAttribute("id", tabId);

        // ui-sdk writes the tab's role and ARIA state once it upgrades; the server writes the first
        output.Attributes.SetAttribute("role", "tab");
        output.Attributes.SetAttribute("aria-selected", isSelected ? "true" : "false");
        output.Attributes.SetAttribute("tabindex", isSelected ? "0" : "-1");

        var tab = new TagBuilder("ui-tabs-tab");
        tab.Attributes["value"] = For;
        if (Disabled ?? false)
        {
            tab.Attributes["disabled"] = "";
        }

        output.PreElement.AppendHtml(tab.RenderStartTag());
        output.PostElement.AppendHtml(tab.RenderEndTag());

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-tabs-trigger", output.GetUserSuppliedClass())
        );

        output.Content.SetHtmlContent(await output.GetChildContentAsync());
    }
}
