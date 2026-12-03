using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Carousel;

public class CarouselPlayToggleTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithContent_WrapsContentWithFor()
    {
        // Arrange
        var sut = new CarouselPlayToggleTagHelper { For = "featured" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            _ => Task.FromResult("<button>Pause</button>")
        );

        // Assert
        var toggle = html.QuerySelector("ui-carousel-play-toggle");
        await Assert.That(toggle?.GetAttribute("data-slot")).IsEqualTo("carousel-play-toggle");
        await Assert.That(toggle?.GetAttribute("for")).IsEqualTo("featured");
        await Assert.That(toggle?.QuerySelector("button")?.TextContent).IsEqualTo("Pause");
    }
}
