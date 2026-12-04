using System.Globalization;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the floating panel that holds a tooltip's hint.
/// </summary>
[HtmlTargetElement("sa-tooltip-content")]
public sealed class TooltipContentTagHelper : StellarAdminTagHelperBase
{
    private const int DefaultSideOffset = 8;

    /// <summary>
    ///     Gets or sets how the tooltip lines up with its trigger.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the alignment. The default is
    ///     <see cref="TooltipAlign.Center" />.
    /// </value>
    [HtmlAttributeName("align")]
    public TooltipAlign? Align { get; set; }

    /// <summary>
    ///     Gets or sets how far the tooltip shifts along its trigger, in pixels.
    /// </summary>
    /// <value>
    ///     The shift in pixels, toward the end of the trigger when positive. The default is 0.
    /// </value>
    [HtmlAttributeName("align-offset")]
    public int? AlignOffset { get; set; }

    /// <summary>
    ///     Gets or sets a CSS selector for the element to position the tooltip against instead of
    ///     its trigger.
    /// </summary>
    [HtmlAttributeName("anchor")]
    public string? Anchor { get; set; }

    /// <summary>
    ///     Gets or sets the space kept between an <c>&lt;sa-tooltip-arrow&gt;</c> and the
    ///     tooltip's corners, in pixels.
    /// </summary>
    /// <value>
    ///     The padding in pixels. The default is 6.
    /// </value>
    [HtmlAttributeName("arrow-padding")]
    public int? ArrowPadding { get; set; }

    /// <summary>
    ///     Gets or sets the space the tooltip keeps from the edges of the viewport, in pixels.
    /// </summary>
    /// <value>
    ///     The space in pixels. The default is 8.
    /// </value>
    [HtmlAttributeName("collision-padding")]
    public int? CollisionPadding { get; set; }

    /// <summary>
    ///     Gets or sets a CSS selector for the element that hosts the tooltip instead of rendering
    ///     it in place.
    /// </summary>
    [HtmlAttributeName("container")]
    public string? Container { get; set; }

    /// <summary>
    ///     Gets or sets the side of its trigger that the tooltip appears on.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the side. The default is
    ///     <see cref="TooltipSide.Top" />.
    /// </value>
    [HtmlAttributeName("side")]
    public TooltipSide? Side { get; set; }

    /// <summary>
    ///     Gets or sets the gap between the tooltip and its trigger, in pixels.
    /// </summary>
    /// <value>
    ///     The gap in pixels. The default is 8.
    /// </value>
    [HtmlAttributeName("side-offset")]
    public int? SideOffset { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-tooltip-content";
        output.TagMode = TagMode.StartTagAndEndTag;

        // Closed until the script upgrades it; ui-sdk owns the attribute from then on
        output.Attributes.SetAttribute("hidden", "");

        output.Attributes.SetAttribute("side", (Side ?? TooltipSide.Top).GetDataAttributeText());
        output.Attributes.SetAttribute(
            "align",
            (Align ?? TooltipAlign.Center).GetDataAttributeText()
        );
        output.Attributes.SetAttribute(
            "side-offset",
            (SideOffset ?? DefaultSideOffset).ToString(CultureInfo.InvariantCulture)
        );

        if (AlignOffset.HasValue)
        {
            output.Attributes.SetAttribute(
                "align-offset",
                AlignOffset.Value.ToString(CultureInfo.InvariantCulture)
            );
        }

        if (CollisionPadding.HasValue)
        {
            output.Attributes.SetAttribute(
                "collision-padding",
                CollisionPadding.Value.ToString(CultureInfo.InvariantCulture)
            );
        }

        if (ArrowPadding.HasValue)
        {
            output.Attributes.SetAttribute(
                "arrow-padding",
                ArrowPadding.Value.ToString(CultureInfo.InvariantCulture)
            );
        }

        if (!string.IsNullOrEmpty(Anchor))
        {
            output.Attributes.SetAttribute("anchor", Anchor);
        }

        if (!string.IsNullOrEmpty(Container))
        {
            output.Attributes.SetAttribute("container", Container);
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-tooltip-content", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
