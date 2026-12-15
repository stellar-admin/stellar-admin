using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a menubar, which joins the <c>sa-menu</c> elements inside it into one bar with a
///     single tab stop.
/// </summary>
/// <remarks>
///     The arrow keys move between the menus, and pointing at another trigger while a menu is open
///     switches to its menu. Menus in a menubar always open as popovers. Name the bar with
///     <c>aria-label</c> when the page has more than one.
/// </remarks>
[HtmlTargetElement("sa-menubar")]
public sealed class MenubarTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets a value that indicates whether every menu in the menubar is disabled.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if no menu can open; otherwise, <see langword="false" />. The
    ///     default is <see langword="false" />.
    /// </value>
    /// <remarks>
    ///     The triggers stay focusable, so the menubar keeps its tab stop.
    /// </remarks>
    [HtmlAttributeName("disabled")]
    public bool? Disabled { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the arrow keys wrap from the last menu to
    ///     the first.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the arrow keys wrap; otherwise, <see langword="false" />.
    ///     The default is <see langword="true" />.
    /// </value>
    [HtmlAttributeName("loop")]
    public bool? Loop { get; set; }

    /// <summary>
    ///     Gets or sets how an open menu treats the rest of the page.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the modality. The default is
    ///     <see cref="MenubarModal.Pointer" />.
    /// </value>
    /// <remarks>
    ///     A menu's own <c>modal</c> overrides it.
    /// </remarks>
    [HtmlAttributeName("modal")]
    public MenubarModal? Modal { get; set; }

    /// <summary>
    ///     Gets or sets which way the menubar lays out its menus.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the orientation. The default is
    ///     <see cref="MenubarOrientation.Horizontal" />.
    /// </value>
    [HtmlAttributeName("orientation")]
    public MenubarOrientation? Orientation { get; set; }

    /// <summary>
    ///     Gets or sets the context of the executing view.
    /// </summary>
    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext? ViewContext { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-menubar";
        output.TagMode = TagMode.StartTagAndEndTag;

        if (Orientation.HasValue)
        {
            output.Attributes.SetAttribute("orientation", Orientation.Value.GetDataAttributeText());
        }

        if (Loop.HasValue)
        {
            output.Attributes.SetAttribute("loop", Loop.Value ? "true" : "false");
        }

        if (Modal.HasValue)
        {
            output.Attributes.SetAttribute("modal", Modal.Value.GetDataAttributeText());
        }

        if (Disabled == true)
        {
            output.Attributes.SetAttribute("disabled", "");
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-menubar", output.GetUserSuppliedClass())
        );

        ModuleScript.AppendOnce(output, ViewContext, "menubar.js");

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    protected override void OnInit(TagHelperContext context)
    {
        SetContext(
            context,
            new MenubarContext { Orientation = Orientation ?? MenubarOrientation.Horizontal }
        );
    }
}
