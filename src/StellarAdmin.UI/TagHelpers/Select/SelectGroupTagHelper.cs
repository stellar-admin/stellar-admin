using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Groups related options inside a select's popup.
/// </summary>
/// <remarks>
///     In a searchable select, groups with no matching options hide automatically.
/// </remarks>
[HtmlTargetElement("sa-select-group")]
public sealed class SelectGroupTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets the heading shown above the group's options.
    /// </summary>
    [HtmlAttributeName("title")]
    public string? Title { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-select-group";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("data-slot", "select-group");
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-select-group", output.GetUserSuppliedClass())
        );

        if (!string.IsNullOrEmpty(Title))
        {
            var heading = new TagBuilder("ui-select-group-label");
            heading.Attributes["data-slot"] = "select-group-label";
            heading.Attributes["class"] = "sa-select-group-label";
            heading.InnerHtml.Append(Title);
            output.PreContent.AppendHtml(heading);
        }

        return Task.CompletedTask;
    }
}
