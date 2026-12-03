using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

internal sealed class CarouselContext
{
    public required CarouselOrientation Orientation { get; init; }

    public int DefaultPage { get; init; } = 1;

    // The indicators so far, for the first paint's selected one when they don't set a page
    public int IndicatorCount { get; set; }

    // ui-sdk writes data-orientation once it upgrades; written here for the first paint
    public static void RenderOrientation(CarouselContext? carouselContext, TagHelperOutput output)
    {
        if (carouselContext is not null)
        {
            output.Attributes.SetAttribute(
                "data-orientation",
                carouselContext.Orientation.GetDataAttributeText()
            );
        }
    }
}
