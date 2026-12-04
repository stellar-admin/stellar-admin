using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders an arrow on a popover panel that points toward its trigger.
/// </summary>
[HtmlTargetElement("sa-popover-arrow")]
public sealed class PopoverArrowTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-popover-arrow";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-popover-arrow", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
