using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders an arrow on a tooltip that points toward its trigger.
/// </summary>
[HtmlTargetElement("sa-tooltip-arrow")]
public sealed class TooltipArrowTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-tooltip-arrow";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-tooltip-arrow", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
