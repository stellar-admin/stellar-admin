using System.Globalization;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the selected option's label, or the placeholder, inside a select trigger.
/// </summary>
[HtmlTargetElement("sa-select-value")]
public sealed class SelectValueTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets the maximum number of selected labels shown in a multi-select before
    ///     summarizing the remainder.
    /// </summary>
    [HtmlAttributeName("max-labels")]
    public int? MaxLabels { get; set; }

    /// <summary>
    ///     Gets or sets the text shown while nothing is selected, overriding the select's
    ///     <c>placeholder</c>.
    /// </summary>
    [HtmlAttributeName("placeholder")]
    public string? Placeholder { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-select-value";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("data-slot", "select-value");

        if (!string.IsNullOrEmpty(Placeholder))
        {
            output.Attributes.SetAttribute("placeholder", Placeholder);
        }

        if (MaxLabels.HasValue)
        {
            output.Attributes.SetAttribute(
                "max-labels",
                MaxLabels.Value.ToString(CultureInfo.InvariantCulture)
            );
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-select-value", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
