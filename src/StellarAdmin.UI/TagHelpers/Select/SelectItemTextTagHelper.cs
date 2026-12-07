using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the text of a select option and highlights the portion matched by a search.
/// </summary>
/// <remarks>
///     Holds text only.
/// </remarks>
[HtmlTargetElement("sa-select-item-text")]
public sealed class SelectItemTextTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-select-item-text";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("data-slot", "select-item-text");
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-select-item-text", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
