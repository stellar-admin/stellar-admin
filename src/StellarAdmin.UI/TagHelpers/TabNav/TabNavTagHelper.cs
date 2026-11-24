using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders navigation links that look like tabs.
/// </summary>
/// <remarks>
///     Holds <c>&lt;sa-tab-nav-link&gt;</c> elements that link to other pages. Name the
///     navigation with <c>aria-label</c> or <c>aria-labelledby</c>. Navigation that doesn't fit
///     its container horizontally scrolls sideways. Needs no script; for tabs that switch
///     between panels on the page, use <c>&lt;sa-tabs&gt;</c>.
/// </remarks>
[HtmlTargetElement("sa-tab-nav")]
public sealed class TabNavTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets the direction in which the links are arranged.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the direction. The default is
    ///     <see cref="TabNavOrientation.Horizontal" />.
    /// </value>
    [HtmlAttributeName("orientation")]
    public TabNavOrientation? Orientation { get; set; }

    /// <summary>
    ///     Gets or sets the visual style of the navigation.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the style. The default is
    ///     <see cref="TabNavVariant.Default" />.
    /// </value>
    [HtmlAttributeName("variant")]
    public TabNavVariant? Variant { get; set; }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var effectiveOrientation = Orientation ?? TabNavOrientation.Horizontal;
        var effectiveVariant = Variant ?? TabNavVariant.Default;

        output.TagName = "nav";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("data-slot", "tab-nav");
        output.Attributes.SetAttribute(
            "data-orientation",
            effectiveOrientation.GetDataAttributeText()
        );
        output.Attributes.SetAttribute("data-variant", effectiveVariant.GetDataAttributeText());
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses(
                "sa-tab-nav",
                "sa-tabs-list",
                effectiveVariant == TabNavVariant.Default
                    ? "sa-tabs-list-variant-default"
                    : "sa-tabs-list-variant-line",
                output.GetUserSuppliedClass()
            )
        );

        output.Content.SetHtmlContent(await output.GetChildContentAsync());
    }
}
