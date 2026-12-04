using System.Globalization;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the floating panel that holds a popover's content.
/// </summary>
[HtmlTargetElement("sa-popover-content")]
public sealed class PopoverContentTagHelper : StellarAdminTagHelperBase
{
    private const int DefaultSideOffset = 8;

    /// <summary>
    ///     Gets or sets how the panel lines up with its trigger.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the alignment. The default is
    ///     <see cref="PopoverAlign.Center" />.
    /// </value>
    [HtmlAttributeName("align")]
    public PopoverAlign? Align { get; set; }

    /// <summary>
    ///     Gets or sets how far the panel shifts along its trigger, in pixels.
    /// </summary>
    /// <value>
    ///     The shift in pixels, toward the end of the trigger when positive. The default is 0.
    /// </value>
    [HtmlAttributeName("align-offset")]
    public int? AlignOffset { get; set; }

    /// <summary>
    ///     Gets or sets a CSS selector for the element to position the panel against instead of
    ///     its trigger.
    /// </summary>
    [HtmlAttributeName("anchor")]
    public string? Anchor { get; set; }

    /// <summary>
    ///     Gets or sets the space kept between an <c>&lt;sa-popover-arrow&gt;</c> and the panel's
    ///     corners, in pixels.
    /// </summary>
    /// <value>
    ///     The padding in pixels. The default is 6.
    /// </value>
    [HtmlAttributeName("arrow-padding")]
    public int? ArrowPadding { get; set; }

    /// <summary>
    ///     Gets or sets the space the panel keeps from the edges of the viewport, in pixels.
    /// </summary>
    /// <value>
    ///     The space in pixels. The default is 8.
    /// </value>
    [HtmlAttributeName("collision-padding")]
    public int? CollisionPadding { get; set; }

    /// <summary>
    ///     Gets or sets a CSS selector for the element that hosts the panel instead of rendering it
    ///     in place.
    /// </summary>
    [HtmlAttributeName("container")]
    public string? Container { get; set; }

    /// <summary>
    ///     Gets or sets where focus goes when the popover closes while focus is inside it.
    /// </summary>
    /// <value>
    ///     A CSS selector for the element to focus, or <c>none</c> to leave focus where it is.
    ///     The default returns focus to the trigger.
    /// </value>
    [HtmlAttributeName("final-focus")]
    public string? FinalFocus { get; set; }

    /// <summary>
    ///     Gets or sets where focus goes when the popover opens.
    /// </summary>
    /// <value>
    ///     <c>auto</c>, <c>content</c>, <c>none</c>, or a CSS selector for the element to focus.
    ///     The default is <c>auto</c>, which focuses the first focusable element inside the panel.
    /// </value>
    [HtmlAttributeName("initial-focus")]
    public string? InitialFocus { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the panel renders in place inside its
    ///     parent's layout instead of floating in the top layer.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to render inline; otherwise, <see langword="false" />. The
    ///     default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("inline")]
    public bool? Inline { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the closed panel stays mounted in the page,
    ///     hidden.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to keep the closed panel mounted; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("keep-mounted")]
    public bool? KeepMounted { get; set; }

    /// <summary>
    ///     Gets or sets the side of its trigger that the panel appears on.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the side. The default is
    ///     <see cref="PopoverSide.Bottom" />.
    /// </value>
    [HtmlAttributeName("side")]
    public PopoverSide? Side { get; set; }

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
        output.TagName = "ui-popover-content";
        output.TagMode = TagMode.StartTagAndEndTag;

        // Closed until the script upgrades it; ui-sdk owns the attribute from then on
        output.Attributes.SetAttribute("hidden", "");

        if (Inline == true)
        {
            output.Attributes.SetAttribute("inline", "");
        }
        else
        {
            output.Attributes.SetAttribute(
                "side",
                (Side ?? PopoverSide.Bottom).GetDataAttributeText()
            );
            output.Attributes.SetAttribute(
                "align",
                (Align ?? PopoverAlign.Center).GetDataAttributeText()
            );
            output.Attributes.SetAttribute(
                "side-offset",
                (SideOffset ?? DefaultSideOffset).ToString(CultureInfo.InvariantCulture)
            );
        }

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

        if (!string.IsNullOrEmpty(InitialFocus))
        {
            output.Attributes.SetAttribute("initial-focus", InitialFocus);
        }

        if (!string.IsNullOrEmpty(FinalFocus))
        {
            output.Attributes.SetAttribute("final-focus", FinalFocus);
        }

        if (KeepMounted == true)
        {
            output.Attributes.SetAttribute("keep-mounted", "");
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-popover-content", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
