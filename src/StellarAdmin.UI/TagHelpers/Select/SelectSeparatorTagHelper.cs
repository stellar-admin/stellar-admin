using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a visual divider between options or groups in a select's popup.
/// </summary>
[HtmlTargetElement("sa-select-separator", TagStructure = TagStructure.WithoutEndTag)]
public sealed class SelectSeparatorTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-select-separator";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("data-slot", "select-separator");
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-select-separator", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
