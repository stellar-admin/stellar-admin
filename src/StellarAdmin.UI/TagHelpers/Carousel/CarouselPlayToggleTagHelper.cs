using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the control that starts and stops an <c>&lt;sa-carousel&gt;</c> rotating through
///     its pages.
/// </summary>
/// <remarks>
///     Put a single button inside it. The button has <c>data-playing</c> while the carousel
///     rotates, and <c>data-paused</c> while rotation is paused, so its label can switch with
///     CSS.
/// </remarks>
[HtmlTargetElement("sa-carousel-play-toggle")]
public sealed class CarouselPlayToggleTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets the <c>id</c> of the carousel this control starts and stops when it isn't
    ///     inside one.
    /// </summary>
    /// <value>
    ///     The <c>id</c> of an <c>&lt;sa-carousel&gt;</c>, or <see langword="null" /> for the
    ///     carousel the control is in. The default is <see langword="null" />.
    /// </value>
    [HtmlAttributeName("for")]
    public string? For { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-carousel-play-toggle";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "carousel-play-toggle");
        CarouselPartRendering.RenderFor(output, For);
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-carousel-play-toggle", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
