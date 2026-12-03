using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a label for a section of menu items.
/// </summary>
[HtmlTargetElement("sa-menu-label")]
public sealed class MenuLabelTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets a value that indicates whether the label is inset.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the label's text aligns with items that have a leading icon;
    ///     otherwise, <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("inset")]
    public bool? Inset { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        // A label in a group or radio group names it; one outside a group is a heading only
        var inGroup = GetContext<MenuGroupContext>(context) != null;
        output.TagName = inGroup ? "ui-menu-group-label" : "div";
        output.TagMode = TagMode.StartTagAndEndTag;

        if (!inGroup)
        {
            output.Attributes.SetAttribute("data-slot", "menu-label");
        }

        if (Inset == true)
        {
            output.Attributes.SetAttribute("data-inset", "true");
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-menu-label", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
