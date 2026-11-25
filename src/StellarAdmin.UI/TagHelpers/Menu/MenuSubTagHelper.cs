using System.Globalization;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a submenu, which pairs an <c>sa-menu-sub-trigger</c> with its
///     <c>sa-menu-sub-content</c>.
/// </summary>
[HtmlTargetElement("sa-menu-sub")]
public sealed class MenuSubTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets how long the pointer rests on a submenu trigger inside this submenu before
    ///     that submenu opens.
    /// </summary>
    /// <value>
    ///     The delay in milliseconds. The default is the delay of the menu or submenu around it.
    /// </value>
    [HtmlAttributeName("delay")]
    public int? Delay { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-menu-sub";
        output.TagMode = TagMode.StartTagAndEndTag;

        if (Delay.HasValue)
        {
            output.Attributes.SetAttribute(
                "delay",
                Delay.Value.ToString(CultureInfo.InvariantCulture)
            );
        }

        return Task.CompletedTask;
    }
}
