using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Displays the selected option's icon inside a select trigger.
/// </summary>
/// <remarks>
///     Place inside <c>&lt;sa-select-trigger&gt;</c> alongside <c>&lt;sa-select-value&gt;</c>, and
///     put icons inside each item's <c>&lt;sa-select-item-icon&gt;</c>.
/// </remarks>
[HtmlTargetElement("sa-select-value-icon")]
public sealed class SelectValueIconTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-select-value-icon";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("data-slot", "select-value-icon");
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-select-value-icon", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
