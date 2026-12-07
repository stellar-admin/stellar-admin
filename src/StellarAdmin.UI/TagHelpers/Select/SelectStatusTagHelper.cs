using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a live status line inside a select's popup for loading, error, or result counts.
/// </summary>
[HtmlTargetElement("sa-select-status")]
public sealed class SelectStatusTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-select-status";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("data-slot", "select-status");
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-select-status", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
