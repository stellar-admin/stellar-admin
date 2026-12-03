using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Carousel;

public class CarouselItemTagHelperTests
{
    [Test]
    public async Task ProcessAsync_InVerticalCarousel_RendersItemWithOrientation()
    {
        // Arrange
        var carousel = new CarouselTagHelper { Orientation = CarouselOrientation.Vertical };
        var sut = new CarouselItemTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            carousel,
            async parent => await TagHelperRenderer.RenderChildAsync(sut, parent)
        );

        // Assert
        var item = html.QuerySelector("ui-carousel > ui-carousel-item");
        await Assert.That(item?.GetAttribute("data-slot")).IsEqualTo("carousel-item");
        await Assert.That(item?.GetAttribute("data-orientation")).IsEqualTo("vertical");
    }
}
