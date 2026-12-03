using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the text of a command menu item and marks the parts that the search matched.
/// </summary>
/// <remarks>
///     Holds text only.
/// </remarks>
[HtmlTargetElement("sa-command-item-text")]
public sealed class CommandItemTextTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-command-item-text";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-command-item-text", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
