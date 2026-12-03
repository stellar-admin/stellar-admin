using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the row of slides inside an <c>&lt;sa-carousel-viewport&gt;</c>.
/// </summary>
/// <remarks>
///     Put the <c>&lt;sa-carousel-item&gt;</c> slides inside it. It's a column when the carousel
///     is vertical. Set <c>--carousel-spacing</c> to change the gap between slides.
/// </remarks>
[HtmlTargetElement("sa-carousel-content")]
public sealed class CarouselContentTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-carousel-content";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "carousel-content");
        CarouselContext.RenderOrientation(GetContext<CarouselContext>(context), output);
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-carousel-content", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
