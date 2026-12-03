using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the panel that holds a submenu's items.
/// </summary>
[HtmlTargetElement("sa-menu-sub-content")]
public sealed class MenuSubContentTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets how the panel lines up with its trigger.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the alignment. The default is
    ///     <see cref="MenuAlign.Start" />.
    /// </value>
    [HtmlAttributeName("align")]
    public MenuAlign? Align { get; set; }

    /// <summary>
    ///     Gets or sets the side of its trigger that the panel appears on.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the side. The default is
    ///     <see cref="MenuSide.Right" />.
    /// </value>
    [HtmlAttributeName("side")]
    public MenuSide? Side { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        MenuInternals.RenderContent(
            output,
            Side ?? MenuSide.Right,
            Align ?? MenuAlign.Start,
            isSubmenu: true
        );

        return Task.CompletedTask;
    }
}
