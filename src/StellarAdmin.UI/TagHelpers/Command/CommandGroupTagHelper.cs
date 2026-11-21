using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a set of related items in a command menu.
/// </summary>
/// <remarks>
///     The group is hidden when none of its items match a search that the browser filters.
/// </remarks>
[HtmlTargetElement("sa-command-group")]
public sealed class CommandGroupTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets the heading shown above the group's items.
    /// </summary>
    [HtmlAttributeName("title")]
    public string? Title { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-command-group";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-command-group", output.GetUserSuppliedClass())
        );

        if (!string.IsNullOrEmpty(Title))
        {
            var heading = new TagBuilder("ui-command-group-label");
            heading.Attributes["class"] = "sa-command-group-heading";
            heading.InnerHtml.Append(Title);
            output.PreContent.AppendHtml(heading);
        }

        return Task.CompletedTask;
    }
}
