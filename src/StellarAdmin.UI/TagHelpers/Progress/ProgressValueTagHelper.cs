using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the value of a progress bar.
/// </summary>
/// <remarks>
///     With no content, the value displays the formatted percentage of the parent progress bar and
///     updates automatically when the progress bar's value changes. Custom content replaces the
///     automatic readout.
/// </remarks>
[HtmlTargetElement("sa-progress-value")]
public sealed class ProgressValueTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-progress-value";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "progress-value");

        var progressContext = GetContext<ProgressContext>(context);
        if (progressContext is not null)
        {
            output.Attributes.SetAttribute(progressContext.StateAttribute, "");
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-progress-value", output.GetUserSuppliedClass())
        );

        var content = await output.GetChildContentAsync();
        if (content.IsEmptyOrWhiteSpace)
        {
            // data-text marks the server-rendered percentage as auto-generated so ui-sdk keeps
            // updating it when the progress bar's value, locale or format changes client-side.
            output.Attributes.SetAttribute("data-text", "");

            if (progressContext?.FormatPercentValue() is { } formatted)
            {
                output.Content.Append(formatted);
            }
        }
        else
        {
            output.Content.SetHtmlContent(content);
        }
    }
}
