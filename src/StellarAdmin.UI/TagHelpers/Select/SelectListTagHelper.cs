using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the scrollable list of items inside a select's popup.
/// </summary>
/// <remarks>
///     Use inside <c>&lt;sa-select-content&gt;</c> alongside <c>&lt;sa-select-input&gt;</c> or
///     <c>&lt;sa-select-status&gt;</c> so those parts stay outside the scroll container.
/// </remarks>
[HtmlTargetElement("sa-select-list")]
public sealed class SelectListTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-select-list";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("data-slot", "select-list");
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-select-list", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
