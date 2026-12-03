using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Carousel;

public class CarouselIndicatorTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WhenEmpty_RendersDotButtonWithLabel()
    {
        // Arrange
        var sut = new CarouselIndicatorTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            outputAttributes: [new("aria-label", "Kyoto")]
        );

        // Assert
        var indicator = html.QuerySelector("ui-carousel-indicator");
        var button = indicator?.QuerySelector("button.sa-carousel-indicator-dot");
        await Assert.That(indicator?.HasAttribute("aria-label")).IsFalse();
        await Assert.That(button?.GetAttribute("type")).IsEqualTo("button");
        await Assert.That(button?.GetAttribute("aria-label")).IsEqualTo("Kyoto");
    }

    [Test]
    public async Task ProcessAsync_InCarousel_SelectsIndicatorOfDefaultPage()
    {
        // Arrange
        var carousel = new CarouselTagHelper { DefaultPage = 2 };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            carousel,
            async parent =>
                await TagHelperRenderer.RenderChildAsync(new CarouselIndicatorTagHelper(), parent)
                + await TagHelperRenderer.RenderChildAsync(new CarouselIndicatorTagHelper(), parent)
                + await TagHelperRenderer.RenderChildAsync(new CarouselIndicatorTagHelper(), parent)
        );

        // Assert
        var selected = html.QuerySelectorAll("ui-carousel-indicator > button")
            .Select(button => button.GetAttribute("aria-selected"))
            .ToList();
        await Assert.That(selected).IsEquivalentTo(new[] { "false", "true", "false" });
    }

    [Test]
    public async Task ProcessAsync_WhenPageIsSet_RendersPage()
    {
        // Arrange
        var sut = new CarouselIndicatorTagHelper { Page = 3 };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert
            .That(html.QuerySelector("ui-carousel-indicator")?.GetAttribute("page"))
            .IsEqualTo("3");
    }

    [Test]
    public async Task ProcessAsync_WithContent_WrapsContent()
    {
        // Arrange
        var sut = new CarouselIndicatorTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            _ => Task.FromResult("<button id=\"own\">1</button>")
        );

        // Assert
        var buttons = html.QuerySelectorAll("ui-carousel-indicator > button");
        await Assert.That(buttons.Length).IsEqualTo(1);
        await Assert.That(buttons[0].Id).IsEqualTo("own");
    }
}
