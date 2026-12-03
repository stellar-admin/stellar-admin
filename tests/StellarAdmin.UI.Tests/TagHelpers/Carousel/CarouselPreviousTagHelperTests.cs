using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Carousel;

public class CarouselPreviousTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WhenEmpty_RendersOutlineIconButtonWithDefaultLabel()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new CarouselPreviousTagHelper(context.Icons);

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var button = html.QuerySelector("ui-carousel-previous > button");
        await Assert.That(button?.GetAttribute("type")).IsEqualTo("button");
        await Assert.That(button?.GetAttribute("aria-label")).IsEqualTo("Previous slide");
        await Assert.That(button?.ClassList.Contains("sa-button-variant-outline")).IsTrue();
        await Assert.That(button?.ClassList.Contains("sa-button-size-icon-sm")).IsTrue();
        await Assert.That(button?.QuerySelector("svg")).IsNotNull();
    }

    [Test]
    public async Task ProcessAsync_WhenEmptyWithAriaLabel_MovesLabelToButton()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new CarouselPreviousTagHelper(context.Icons)
        {
            Variant = ButtonVariant.Ghost,
            Size = ButtonSize.Icon,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            outputAttributes: [new("aria-label", "Destinations")]
        );

        // Assert
        var part = html.QuerySelector("ui-carousel-previous");
        var button = part?.QuerySelector("button");
        await Assert.That(part?.HasAttribute("aria-label")).IsFalse();
        await Assert.That(button?.GetAttribute("aria-label")).IsEqualTo("Destinations");
        await Assert.That(button?.ClassList.Contains("sa-button-variant-ghost")).IsTrue();
        await Assert.That(button?.ClassList.Contains("sa-button-size-icon")).IsTrue();
    }

    [Test]
    public async Task ProcessAsync_WithContent_WrapsContent()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new CarouselPreviousTagHelper(context.Icons);

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            _ => Task.FromResult("<button id=\"own\">Go</button>")
        );

        // Assert
        var buttons = html.QuerySelectorAll("ui-carousel-previous > button");
        await Assert.That(buttons.Length).IsEqualTo(1);
        await Assert.That(buttons[0].Id).IsEqualTo("own");
    }

    [Test]
    public async Task ProcessAsync_WhenForIsSet_RendersFor()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new CarouselPreviousTagHelper(context.Icons) { For = "featured" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert
            .That(html.QuerySelector("ui-carousel-previous")?.GetAttribute("for"))
            .IsEqualTo("featured");
    }
}
