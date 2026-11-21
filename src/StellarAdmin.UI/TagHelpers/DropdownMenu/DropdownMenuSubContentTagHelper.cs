using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the panel that holds a submenu's items.
/// </summary>
[HtmlTargetElement("sa-dropdown-menu-sub-content")]
public sealed class DropdownMenuSubContentTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets how the panel lines up with its trigger.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the alignment. The default is
    ///     <see cref="DropdownMenuAlign.Start" />.
    /// </value>
    [HtmlAttributeName("align")]
    public DropdownMenuAlign? Align { get; set; }

    /// <summary>
    ///     Gets or sets the side of its trigger that the panel appears on.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the side. The default is
    ///     <see cref="DropdownMenuSide.Right" />.
    /// </value>
    [HtmlAttributeName("side")]
    public DropdownMenuSide? Side { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        DropdownMenuInternals.RenderContent(
            output,
            Side ?? DropdownMenuSide.Right,
            Align ?? DropdownMenuAlign.Start,
            isSubmenu: true
        );

        return Task.CompletedTask;
    }
}
