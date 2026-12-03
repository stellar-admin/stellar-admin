using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Carousel;

public class CarouselTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WhenAttributesAreSet_RendersThemOnCarousel()
    {
        // Arrange
        var sut = new CarouselTagHelper
        {
            Orientation = CarouselOrientation.Vertical,
            Align = CarouselAlign.Center,
            SlidesPerPage = "3",
            DefaultPage = 2,
            Loop = true,
            SkipSnaps = true,
            DragFree = true,
            Drag = false,
            DefaultPlaying = true,
            Interval = 4000,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-carousel");
        await Assert.That(root?.GetAttribute("data-slot")).IsEqualTo("carousel");
        await Assert.That(root?.GetAttribute("orientation")).IsEqualTo("vertical");
        await Assert.That(root?.GetAttribute("data-orientation")).IsEqualTo("vertical");
        await Assert.That(root?.GetAttribute("align")).IsEqualTo("center");
        await Assert.That(root?.GetAttribute("slides-per-page")).IsEqualTo("3");
        await Assert.That(root?.GetAttribute("default-page")).IsEqualTo("2");
        await Assert.That(root?.HasAttribute("loop")).IsTrue();
        await Assert.That(root?.HasAttribute("skip-snaps")).IsTrue();
        await Assert.That(root?.HasAttribute("drag-free")).IsTrue();
        await Assert.That(root?.GetAttribute("drag")).IsEqualTo("false");
        await Assert.That(root?.HasAttribute("default-playing")).IsTrue();
        await Assert.That(root?.GetAttribute("interval")).IsEqualTo("4000");
    }

    [Test]
    public async Task ProcessAsync_WhenAttributesAreNotSet_LeavesDefaultsToCarousel()
    {
        // Arrange
        var sut = new CarouselTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-carousel");
        await Assert.That(root?.GetAttribute("data-orientation")).IsEqualTo("horizontal");
        await Assert.That(root?.HasAttribute("orientation")).IsFalse();
        await Assert.That(root?.HasAttribute("align")).IsFalse();
        await Assert.That(root?.HasAttribute("slides-per-page")).IsFalse();
        await Assert.That(root?.HasAttribute("default-page")).IsFalse();
        await Assert.That(root?.HasAttribute("loop")).IsFalse();
        await Assert.That(root?.HasAttribute("drag")).IsFalse();
        await Assert.That(root?.HasAttribute("default-playing")).IsFalse();
        await Assert.That(root?.HasAttribute("interval")).IsFalse();
    }

    [Test]
    [Arguments("auto")]
    [Arguments("Auto")]
    public async Task ProcessAsync_WhenSlidesPerPageIsAuto_RendersAuto(string slidesPerPage)
    {
        // Arrange
        var sut = new CarouselTagHelper { SlidesPerPage = slidesPerPage };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert
            .That(html.QuerySelector("ui-carousel")?.GetAttribute("slides-per-page"))
            .IsEqualTo("auto");
    }

    [Test]
    [Arguments("0")]
    [Arguments("-1")]
    [Arguments("two")]
    [Arguments("1.5")]
    public async Task ProcessAsync_WhenSlidesPerPageIsInvalid_Throws(string slidesPerPage)
    {
        // Arrange
        var sut = new CarouselTagHelper { SlidesPerPage = slidesPerPage };

        // Act
        var act = async () => await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert.That(act).Throws<InvalidOperationException>();
    }
}
