using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the content that a command menu shows when no items match the search.
/// </summary>
[HtmlTargetElement("sa-command-empty")]
public sealed class CommandEmptyTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-command-empty";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-command-empty", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
