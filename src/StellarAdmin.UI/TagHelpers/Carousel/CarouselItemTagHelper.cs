using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a slide in an <c>&lt;sa-carousel-content&gt;</c>.
/// </summary>
/// <remarks>
///     A slide fills the viewport by default. Set its <c>flex-basis</c> to show more than one at a
///     time. Screen readers name it by its position, such as "2 of 5", unless it has an
///     <c>aria-label</c> of its own.
/// </remarks>
[HtmlTargetElement("sa-carousel-item")]
public sealed class CarouselItemTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-carousel-item";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "carousel-item");
        CarouselContext.RenderOrientation(GetContext<CarouselContext>(context), output);
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-carousel-item", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
