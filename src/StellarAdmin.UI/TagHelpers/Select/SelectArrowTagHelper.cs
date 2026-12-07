using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders an arrow on a select's popup that points toward its trigger.
/// </summary>
[HtmlTargetElement("sa-select-arrow", TagStructure = TagStructure.WithoutEndTag)]
public sealed class SelectArrowTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-select-arrow";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("data-slot", "select-arrow");
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-select-arrow", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
