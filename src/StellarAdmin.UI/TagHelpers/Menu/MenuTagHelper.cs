using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a menu, which pairs a trigger with its content.
/// </summary>
/// <remarks>
///     Give the menu an <c>id</c> to open it from an <c>sa-menu-trigger</c> elsewhere on the page,
///     with that trigger's <c>for</c>.
/// </remarks>
[HtmlTargetElement("sa-menu")]
public sealed class MenuTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets how long the pointer rests on a submenu trigger before its submenu opens.
    /// </summary>
    /// <value>
    ///     The delay in milliseconds. The default is 100.
    /// </value>
    [HtmlAttributeName("delay")]
    public int? Delay { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether Escape, a press outside the menu or focus
    ///     leaving it can close the menu.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the menu can be dismissed; otherwise,
    ///     <see langword="false" />. The default is <see langword="true" />.
    /// </value>
    /// <remarks>
    ///     The trigger and choosing an item still close the menu. The menu raises a
    ///     <c>dismissattempt</c> event when it refuses a dismissal.
    /// </remarks>
    [HtmlAttributeName("dismissible")]
    public bool? Dismissible { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the arrow keys wrap from the last item to
    ///     the first.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the arrow keys wrap; otherwise, <see langword="false" />.
    ///     The default is <see langword="true" />.
    /// </value>
    [HtmlAttributeName("loop")]
    public bool? Loop { get; set; }

    /// <summary>
    ///     Gets or sets how the open menu treats the rest of the page.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the modality. The default is
    ///     <see cref="MenuModal.Pointer" />.
    /// </value>
    [HtmlAttributeName("modal")]
    public MenuModal? Modal { get; set; }

    /// <summary>
    ///     Gets or sets how the menu presents its panel.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the presentation. The default is
    ///     <see cref="MenuPresentation.Popover" />.
    /// </value>
    /// <remarks>
    ///     A menu opened from an <c>sa-menu-context-trigger</c> is always a panel.
    /// </remarks>
    [HtmlAttributeName("presentation")]
    public MenuPresentation? Presentation { get; set; }

    /// <summary>
    ///     Gets or sets the context of the executing view.
    /// </summary>
    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext? ViewContext { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-menu";
        output.TagMode = TagMode.StartTagAndEndTag;

        if (Presentation.HasValue)
        {
            output.Attributes.SetAttribute(
                "presentation",
                Presentation.Value.GetDataAttributeText()
            );
        }

        if (Modal.HasValue)
        {
            output.Attributes.SetAttribute("modal", Modal.Value.GetDataAttributeText());
        }

        if (Dismissible.HasValue)
        {
            output.Attributes.SetAttribute("dismissible", Dismissible.Value ? "true" : "false");
        }

        if (Loop.HasValue)
        {
            output.Attributes.SetAttribute("loop", Loop.Value ? "true" : "false");
        }

        if (Delay.HasValue)
        {
            output.Attributes.SetAttribute(
                "delay",
                Delay.Value.ToString(CultureInfo.InvariantCulture)
            );
        }

        ModuleScript.AppendOnce(output, ViewContext, "menu.js");

        return Task.CompletedTask;
    }
}
