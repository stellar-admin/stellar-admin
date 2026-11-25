using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders an area that opens a menu at the pointer when it's right-clicked or long-pressed.
/// </summary>
/// <remarks>
///     Place it in an <c>sa-menu</c>, in place of an <c>sa-menu-trigger</c>. The area takes a tab
///     stop, so Shift+F10 and the context menu key open the menu from the keyboard.
/// </remarks>
[HtmlTargetElement("sa-menu-context-trigger")]
public sealed class MenuContextTriggerTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets a value that indicates whether the area is disabled.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the area shows the browser's own menu instead; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("disabled")]
    public bool? Disabled { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-menu-context-trigger";
        output.TagMode = TagMode.StartTagAndEndTag;

        if (!output.Attributes.ContainsName("tabindex"))
        {
            output.Attributes.SetAttribute("tabindex", "0");
        }

        if (Disabled == true)
        {
            output.Attributes.SetAttribute("disabled", "");
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-menu-context-trigger", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
