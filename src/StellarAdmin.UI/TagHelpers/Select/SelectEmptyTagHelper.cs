using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the message a searchable select shows when no items match the search.
/// </summary>
[HtmlTargetElement("sa-select-empty")]
public sealed class SelectEmptyTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-select-empty";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("data-slot", "select-empty");
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-select-empty", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
