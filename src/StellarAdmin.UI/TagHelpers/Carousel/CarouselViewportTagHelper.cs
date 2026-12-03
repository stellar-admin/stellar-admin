using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the scrolling window of an <c>&lt;sa-carousel&gt;</c>.
/// </summary>
/// <remarks>
///     Put an <c>&lt;sa-carousel-content&gt;</c> with the slides inside it. The viewport scrolls
///     and snaps natively, and takes focus for the arrow keys. Give it a height when the carousel
///     is vertical.
/// </remarks>
[HtmlTargetElement("sa-carousel-viewport")]
public sealed class CarouselViewportTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-carousel-viewport";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "carousel-viewport");
        CarouselContext.RenderOrientation(GetContext<CarouselContext>(context), output);
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-carousel-viewport", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
