using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the button that opens and closes a menu.
/// </summary>
/// <remarks>
///     Inside an <c>sa-menu</c>, the trigger opens that menu. Elsewhere on the page, it opens the
///     menu that its <c>for</c> names.
/// </remarks>
[HtmlTargetElement("sa-menu-trigger")]
public sealed class MenuTriggerTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets the <c>id</c> of the <c>sa-menu</c> that the trigger opens from outside it.
    /// </summary>
    [HtmlAttributeName("for")]
    public string? For { get; set; }

    /// <summary>
    ///     Gets or sets a keyboard shortcut that opens the menu from anywhere on the page, such as
    ///     <c>mod+j</c>.
    /// </summary>
    /// <remarks>
    ///     <c>mod</c> is Command on Apple platforms and Ctrl elsewhere.
    /// </remarks>
    [HtmlAttributeName("shortcut")]
    public string? Shortcut { get; set; }

    /// <summary>
    ///     Gets or sets the size of the button.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the size. The default is
    ///     <see cref="ButtonSize.Default" />.
    /// </value>
    [HtmlAttributeName("size")]
    public ButtonSize? Size { get; set; }

    /// <summary>
    ///     Gets or sets the visual style of the button.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the visual style. The default is
    ///     <see cref="ButtonVariant.Outline" />.
    /// </value>
    [HtmlAttributeName("variant")]
    public ButtonVariant? Variant { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "button";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("type", "button");
        var trigger = new TagBuilder("ui-menu-trigger");
        if (!string.IsNullOrEmpty(For))
        {
            trigger.Attributes["for"] = For;
        }

        if (!string.IsNullOrEmpty(Shortcut))
        {
            trigger.Attributes["shortcut"] = Shortcut;
        }

        output.PreElement.AppendHtml(trigger.RenderStartTag());
        output.PostElement.AppendHtml("</ui-menu-trigger>");

        ButtonRenderingHelper.RenderAttributes(
            output,
            Variant ?? ButtonVariant.Outline,
            Size ?? ButtonSize.Default
        );

        return Task.CompletedTask;
    }
}
