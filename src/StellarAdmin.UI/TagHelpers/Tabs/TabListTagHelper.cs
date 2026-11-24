using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a list of tabs.
/// </summary>
/// <remarks>
///     Place the list inside a <c>&lt;sa-tabs&gt;</c>, with a <c>&lt;sa-tab&gt;</c> for each
///     panel. Name the list with <c>aria-label</c> or <c>aria-labelledby</c>. A horizontal list
///     that doesn't fit its container scrolls sideways.
/// </remarks>
[HtmlTargetElement("sa-tab-list")]
public sealed class TabListTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets the direction in which the tabs are arranged.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the direction. The default is
    ///     <see cref="TabListOrientation.Horizontal" />.
    /// </value>
    [HtmlAttributeName("orientation")]
    public TabListOrientation? Orientation { get; set; }

    /// <summary>
    ///     Gets or sets the visual style of the tab list.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the style. The default is
    ///     <see cref="TabListVariant.Default" />.
    /// </value>
    [HtmlAttributeName("variant")]
    public TabListVariant? Variant { get; set; }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">
    ///     The list isn't inside a <c>&lt;sa-tabs&gt;</c>.
    /// </exception>
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var effectiveOrientation = Orientation ?? TabListOrientation.Horizontal;
        var effectiveVariant = Variant ?? TabListVariant.Default;
        var isVertical = effectiveOrientation == TabListOrientation.Vertical;

        var tabs =
            GetContext<TabsContext>(context)
            ?? throw new InvalidOperationException(
                "<sa-tab-list> must be inside <sa-tabs>. For links, use <sa-tab-nav>."
            );
        tabs.IsVertical = isVertical;

        output.TagName = "ui-tabs-list";
        output.TagMode = TagMode.StartTagAndEndTag;

        // ui-sdk writes data-slot and data-orientation once it upgrades; the server writes the first
        output.Attributes.SetAttribute("data-slot", "tabs-list");
        output.Attributes.SetAttribute(
            "data-orientation",
            effectiveOrientation.GetDataAttributeText()
        );
        output.Attributes.SetAttribute("data-variant", effectiveVariant.GetDataAttributeText());
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses(
                "sa-tabs-list",
                effectiveVariant == TabListVariant.Default
                    ? "sa-tabs-list-variant-default"
                    : "sa-tabs-list-variant-line",
                output.GetUserSuppliedClass()
            )
        );

        output.Content.SetHtmlContent(await output.GetChildContentAsync());
    }
}
