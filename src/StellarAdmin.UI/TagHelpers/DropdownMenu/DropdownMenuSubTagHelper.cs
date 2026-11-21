using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a submenu, which pairs an <c>sa-dropdown-menu-sub-trigger</c> with its
///     <c>sa-dropdown-menu-sub-content</c>.
/// </summary>
[HtmlTargetElement("sa-dropdown-menu-sub")]
public sealed class DropdownMenuSubTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-menu-sub";
        output.TagMode = TagMode.StartTagAndEndTag;

        return Task.CompletedTask;
    }
}
