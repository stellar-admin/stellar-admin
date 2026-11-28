using System.Globalization;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the panel that holds a menu's items.
/// </summary>
[HtmlTargetElement("sa-menu-content")]
public sealed class MenuContentTagHelper : StellarAdminTagHelperBase
{
    private const int MenubarAlignOffset = -4;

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
    ///     Gets or sets how far the panel shifts along its trigger, in pixels.
    /// </summary>
    /// <value>
    ///     The shift in pixels, toward the end of the trigger when positive. The default is 0.
    /// </value>
    /// <remarks>
    ///     Unless it's set, a panel in an <c>sa-menubar</c> shifts by -4 to line up with the bar's
    ///     edge.
    /// </remarks>
    [HtmlAttributeName("align-offset")]
    public int? AlignOffset { get; set; }

    /// <summary>
    ///     Gets or sets the space the panel keeps from the edges of the viewport, in pixels.
    /// </summary>
    /// <value>
    ///     The space in pixels. The default is 8.
    /// </value>
    [HtmlAttributeName("collision-padding")]
    public int? CollisionPadding { get; set; }

    /// <summary>
    ///     Gets or sets where focus goes when the menu closes while focus is inside it.
    /// </summary>
    /// <value>
    ///     A CSS selector for the element to focus, or <c>none</c> to leave focus where it is.
    ///     The default returns focus to the trigger.
    /// </value>
    [HtmlAttributeName("final-focus")]
    public string? FinalFocus { get; set; }

    /// <summary>
    ///     Gets or sets the side of its trigger that the panel appears on.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the side. The default is
    ///     <see cref="MenuSide.Bottom" />.
    /// </value>
    /// <remarks>
    ///     In a vertical <c>sa-menubar</c>, the default is <see cref="MenuSide.Right" />.
    /// </remarks>
    [HtmlAttributeName("side")]
    public MenuSide? Side { get; set; }

    /// <summary>
    ///     Gets or sets the gap between the panel and its trigger, in pixels.
    /// </summary>
    /// <value>
    ///     The gap in pixels. The default is 8.
    /// </value>
    [HtmlAttributeName("side-offset")]
    public int? SideOffset { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        // In a menubar, the panel lines up with the bar's edge rather than the trigger's
        var menubar = GetContext<MenubarContext>(context);
        var defaultSide =
            menubar?.Orientation == MenubarOrientation.Vertical ? MenuSide.Right : MenuSide.Bottom;
        var alignOffset = AlignOffset ?? (menubar != null ? MenubarAlignOffset : null);

        MenuInternals.RenderContent(
            output,
            Side ?? defaultSide,
            Align ?? MenuAlign.Start,
            sideOffset: SideOffset
        );

        if (alignOffset.HasValue)
        {
            output.Attributes.SetAttribute(
                "align-offset",
                alignOffset.Value.ToString(CultureInfo.InvariantCulture)
            );
        }

        if (CollisionPadding.HasValue)
        {
            output.Attributes.SetAttribute(
                "collision-padding",
                CollisionPadding.Value.ToString(CultureInfo.InvariantCulture)
            );
        }

        if (!string.IsNullOrEmpty(FinalFocus))
        {
            output.Attributes.SetAttribute("final-focus", FinalFocus);
        }

        return Task.CompletedTask;
    }
}
