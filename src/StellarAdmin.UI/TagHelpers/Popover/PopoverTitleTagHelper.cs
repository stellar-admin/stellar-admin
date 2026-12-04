using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the title of a popover, which gives it its accessible name.
/// </summary>
[HtmlTargetElement("sa-popover-title")]
public sealed class PopoverTitleTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets a value that indicates whether the title binds its first child element,
    ///     such as a heading, instead of rendering its own box.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to bind the first child element; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("as-child")]
    public bool? AsChild { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-popover-title";
        output.TagMode = TagMode.StartTagAndEndTag;

        if (AsChild == true)
        {
            output.Attributes.SetAttribute("as-child", "");
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-popover-title", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
