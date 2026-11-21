using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a dropdown menu, which pairs a trigger with its content.
/// </summary>
/// <remarks>
///     Requires <c>stellar-admin.js</c>.
/// </remarks>
[HtmlTargetElement("sa-dropdown-menu")]
public sealed class DropdownMenuTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-menu";
        output.TagMode = TagMode.StartTagAndEndTag;

        return Task.CompletedTask;
    }
}
