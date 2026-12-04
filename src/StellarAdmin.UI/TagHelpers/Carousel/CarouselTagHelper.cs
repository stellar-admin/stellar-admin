using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a carousel that pages through slides with native scrolling, keyboard controls and
///     optional rotation.
/// </summary>
/// <remarks>
///     Put an <c>&lt;sa-carousel-viewport&gt;</c> inside it, holding an
///     <c>&lt;sa-carousel-content&gt;</c> with the <c>&lt;sa-carousel-item&gt;</c> slides, then add
///     the controls you need. Name the carousel with <c>aria-label</c>. Script can page it with the
///     element's <c>page</c> property or its <c>api</c>, and listen for <c>pagechange</c>.
/// </remarks>
[HtmlTargetElement("sa-carousel")]
public sealed class CarouselTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets the direction in which the slides scroll.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the scroll direction. The default is
    ///     <see cref="CarouselOrientation.Horizontal" />.
    /// </value>
    [HtmlAttributeName("orientation")]
    public CarouselOrientation? Orientation { get; set; }

    /// <summary>
    ///     Gets or sets where a page lines up in the viewport.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies where a page lines up. The default is
    ///     <see cref="CarouselAlign.Start" />.
    /// </value>
    [HtmlAttributeName("align")]
    public CarouselAlign? Align { get; set; }

    /// <summary>
    ///     Gets or sets how many slides one page holds.
    /// </summary>
    /// <value>
    ///     A whole number of slides, such as <c>3</c>, or <c>auto</c> to fit as many as the
    ///     viewport shows. Next moves this many, and each indicator stands for this many. The
    ///     default is <c>1</c>.
    /// </value>
    [HtmlAttributeName("slides-per-page")]
    public string? SlidesPerPage { get; set; }

    /// <summary>
    ///     Gets or sets the page the carousel starts on.
    /// </summary>
    /// <value>
    ///     The page, from 1. The default is 1.
    /// </value>
    [HtmlAttributeName("default-page")]
    public int? DefaultPage { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the slides go round.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if Next on the last page goes to the first and Previous on the
    ///     first page goes to the last; otherwise, <see langword="false" />. The default is
    ///     <see langword="false" />.
    /// </value>
    [HtmlAttributeName("loop")]
    public bool? Loop { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether a fast swipe can pass over pages.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if a fast swipe can move more than one page; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("skip-snaps")]
    public bool? SkipSnaps { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether swipes and drags coast to wherever they
    ///     stop instead of a page.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if swipes and drags coast freely, and the nearest page becomes
    ///     the current one; otherwise, <see langword="false" />. The default is
    ///     <see langword="false" />.
    /// </value>
    [HtmlAttributeName("drag-free")]
    public bool? DragFree { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether swiping, dragging and scrolling move the
    ///     slides.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if swiping, dragging and scrolling move the slides;
    ///     <see langword="false" /> if only the controls, the keyboard and script do. The default
    ///     is <see langword="true" />.
    /// </value>
    [HtmlAttributeName("drag")]
    public bool? Drag { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the carousel starts rotating through its
    ///     pages.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if it starts rotating; otherwise, <see langword="false" />. It
    ///     doesn't start when the user prefers reduced motion. The default is
    ///     <see langword="false" />.
    /// </value>
    [HtmlAttributeName("default-playing")]
    public bool? DefaultPlaying { get; set; }

    /// <summary>
    ///     Gets or sets how long each page shows while the carousel rotates.
    /// </summary>
    /// <value>
    ///     The time in milliseconds. The default is 5000.
    /// </value>
    [HtmlAttributeName("interval")]
    public int? Interval { get; set; }

    /// <inheritdoc />
    protected override void OnInit(TagHelperContext context)
    {
        SetContext(
            context,
            new CarouselContext
            {
                Orientation = Orientation ?? CarouselOrientation.Horizontal,
                DefaultPage = DefaultPage ?? 1,
            }
        );
    }

    /// <inheritdoc />
    /// <summary>
    ///     Gets or sets the context of the executing view.
    /// </summary>
    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext? ViewContext { get; set; }

    /// <exception cref="InvalidOperationException">
    ///     <see cref="SlidesPerPage" /> is neither a whole number above zero nor <c>auto</c>.
    /// </exception>
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-carousel";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "carousel");
        output.Attributes.SetAttribute(
            "data-orientation",
            (Orientation ?? CarouselOrientation.Horizontal).GetDataAttributeText()
        );

        if (Orientation is { } orientation)
        {
            output.Attributes.SetAttribute("orientation", orientation.GetDataAttributeText());
        }

        if (Align is { } align)
        {
            output.Attributes.SetAttribute("align", align.GetDataAttributeText());
        }

        if (SlidesPerPage is not null)
        {
            output.Attributes.SetAttribute("slides-per-page", GetSlidesPerPageText());
        }

        if (DefaultPage is { } defaultPage)
        {
            output.Attributes.SetAttribute(
                "default-page",
                defaultPage.ToString(CultureInfo.InvariantCulture)
            );
        }

        SetBooleanAttribute(output, "loop", Loop);
        SetBooleanAttribute(output, "skip-snaps", SkipSnaps);
        SetBooleanAttribute(output, "drag-free", DragFree);
        SetBooleanAttribute(output, "default-playing", DefaultPlaying);
        if (Drag == false)
        {
            output.Attributes.SetAttribute("drag", "false");
        }

        if (Interval is { } interval)
        {
            output.Attributes.SetAttribute(
                "interval",
                interval.ToString(CultureInfo.InvariantCulture)
            );
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-carousel", output.GetUserSuppliedClass())
        );

        ModuleScript.AppendOnce(output, ViewContext, "carousel.js");

        return Task.CompletedTask;
    }

    private static void SetBooleanAttribute(TagHelperOutput output, string name, bool? value)
    {
        if (value == true)
        {
            output.Attributes.SetAttribute(name, "");
        }
    }

    private string GetSlidesPerPageText()
    {
        var text = SlidesPerPage!.Trim();
        if (string.Equals(text, "auto", StringComparison.OrdinalIgnoreCase))
        {
            return "auto";
        }

        if (
            int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var count)
            && count > 0
        )
        {
            return count.ToString(CultureInfo.InvariantCulture);
        }

        throw new InvalidOperationException(
            $"<sa-carousel> slides-per-page must be a whole number above zero or \"auto\", not \"{SlidesPerPage}\"."
        );
    }
}
