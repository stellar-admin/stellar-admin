using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the description of a popover, below its title.
/// </summary>
[HtmlTargetElement("sa-popover-description")]
public sealed class PopoverDescriptionTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets a value that indicates whether the description binds its first child
    ///     element instead of rendering its own box.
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
        output.TagName = "ui-popover-description";
        output.TagMode = TagMode.StartTagAndEndTag;

        if (AsChild == true)
        {
            output.Attributes.SetAttribute("as-child", "");
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-popover-description", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
