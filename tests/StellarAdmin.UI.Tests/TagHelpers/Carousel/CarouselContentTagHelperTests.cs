using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Carousel;

public class CarouselContentTagHelperTests
{
    [Test]
    public async Task ProcessAsync_InVerticalCarousel_RendersContentWithOrientation()
    {
        // Arrange
        var carousel = new CarouselTagHelper { Orientation = CarouselOrientation.Vertical };
        var sut = new CarouselContentTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            carousel,
            async parent => await TagHelperRenderer.RenderChildAsync(sut, parent)
        );

        // Assert
        var content = html.QuerySelector("ui-carousel > ui-carousel-content");
        await Assert.That(content?.GetAttribute("data-slot")).IsEqualTo("carousel-content");
        await Assert.That(content?.GetAttribute("data-orientation")).IsEqualTo("vertical");
    }
}
