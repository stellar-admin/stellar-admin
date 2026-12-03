using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Carousel;

public class CarouselIndicatorGroupTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WhenForIsSet_RendersGroupWithFor()
    {
        // Arrange
        var sut = new CarouselIndicatorGroupTagHelper { For = "featured" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var group = html.QuerySelector("ui-carousel-indicator-group");
        await Assert.That(group?.GetAttribute("data-slot")).IsEqualTo("carousel-indicator-group");
        await Assert.That(group?.GetAttribute("for")).IsEqualTo("featured");
    }
}
