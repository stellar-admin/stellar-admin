using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Carousel;

public class CarouselViewportTagHelperTests
{
    [Test]
    public async Task ProcessAsync_InVerticalCarousel_RendersViewportWithOrientation()
    {
        // Arrange
        var carousel = new CarouselTagHelper { Orientation = CarouselOrientation.Vertical };
        var sut = new CarouselViewportTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            carousel,
            async parent => await TagHelperRenderer.RenderChildAsync(sut, parent)
        );

        // Assert
        var viewport = html.QuerySelector("ui-carousel > ui-carousel-viewport");
        await Assert.That(viewport?.GetAttribute("data-slot")).IsEqualTo("carousel-viewport");
        await Assert.That(viewport?.GetAttribute("data-orientation")).IsEqualTo("vertical");
    }
}
